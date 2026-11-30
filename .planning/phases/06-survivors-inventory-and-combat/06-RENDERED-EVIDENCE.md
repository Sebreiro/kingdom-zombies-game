# Phase 6 rendered and phase-end evidence

This record holds the Phase 6 phase-end runs at 1280×720 on the development Windows desktop. It keeps the per-case outcomes, image identities, qualitative findings and failure history. The failure history is never rewritten. Later repair and final runs are appended below it.

## Current status

**Not accepted.** The first fresh phase-end run failed. It recorded 66 passed, 39 failed and 18 blocked of 123 selected cases, and both Critical smoke cases failed. The repairs change reviewed source. They need a fresh independent review, a focused rerun of the failed and blocked cases, then a fresh full run of the selected set. None of these has happened yet. No case below is credited as a Phase 6 pass until the final run on the repaired, reviewed source passes.

The focused rerun (Run 2, below) did not pass: 28 passed, 13 failed and 16 blocked of the 57 run-1 cases. The one newly affected case passed, with P1–P4 pending.

The focused attempt after repair rounds 1 and 2 (Run 2a, below) did not pass either: 27 passed, 28 failed and 2 blocked of the 57 run-1 cases. The one newly affected case passed again, with P1–P4 pending.

The focused attempt after repair round 3 (Run 2b, below) did not pass: 51 passed, 6 failed and 0 blocked of the 57 run-1 cases. All 18 `phase06.inspection` cases passed. The one newly affected case passed, with P1–P4 pending.

The focused attempt after repair rounds 4 and 5 (Run 2c, below) did not pass: 55 passed, 1 failed and 0 blocked of the 56 run-1 cases that are not planned under D-49. The failure is `lan-checks.rendered.timing` (`TIMING_OVER_LIMIT`). The one newly affected case passed, with P1–P4 pending.

The focused attempt after repair round 6 (Run 2d, below) passed: 55 of 55 run-1 cases and the one newly affected case, with P1–P4 pending.

**Run 3, the fresh full selected-set run of 06-15 (below), is the phase's final rendered run.** On the reviewed revision `aa5682b` it passed 155 of 164 selected checks, with 0 blocked. Both Critical smoke cases, all six solo, all three LAN (host and one guest under D-49), all six headless, the Release package and all 18 handoff inspections passed. The 9 failures are exactly the rows the orchestrator scoped out before this run: `asset-pipeline.runner.prelaunch-source`, which is expected-blocked under D-46, and the eight deferred Phase 4 recipe cases (repair round 3 scope decisions 1 and 2). They are recorded as specifically blocked rows, not as passes. The runner reports `fail` because of them. No source was repaired after the run. P1–P4 and the creator's image judgments stay pending.

## Run 1: initial phase-end selection (failed)

| Field | Value |
| --- | --- |
| Invocation | `ee17949e-45ed-4486-9915-dc0b7029cdf1` |
| Tested revision | `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` (clean worktree) |
| Review record | `.local/temp/phase06-review.json`: revision `a9ac95f`, reviewed source `17fb851c2bfd81ba050fa094527ef21d7707690c`, reviewer "Independent Phase 6 code reviewer", status `clean` |
| Comparison base | `origin/dev` at `b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6`, with 177 changed paths |
| Command | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 6 --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64, Node 24.22.1, .NET SDK 10.0.404 / runtime 10.0.15, Godot 4.7.2 Mono, 1280×720 |
| Timing | Started `2026-11-24T21:43:57.588Z` and finished `2026-11-24T23:37:17.330Z` (6799.742 s) |
| Status | `fail`: 66 passed, 39 failed, 18 blocked, with 4 image reviews (P1–P4) pending |
| Selection | 123 selected (Critical smoke 2, phase baseline 38, declared input changed 27, affected regressions 56). 188 omitted, and none of them receives credit |

The run completed. The earlier session was interrupted after it finished and before its outcome was recorded. No game, test or runner process from that session was still running when this record was written.

### Omissions

| Reason | Count |
| --- | ---: |
| Unaffected and outside the smoke set or the phase scope | 43 |
| Pending procedure owned by Phase 5 | 25 |
| Pending procedure owned by Phase 6 (`A-05`, `A-22`, `A-23`, `A-27`) | 4 |
| Pending procedures owned by Phases 7, 8, 9 and 10 | 18, 25, 44, 5 |
| Pending procedure owned by Phase 11 | 24 |

### Groups

| Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | ---: | ---: | ---: | ---: | ---: |
| basic | 4 | 0 | 0 | 1 | 61.079 s |
| phase06.solo | 0 | 4 | 2 | 0 (one solo process actually ran) | 63.861 s |
| phase06.lan | 0 | 3 | 0 | 0 (host and three guests actually ran) | 75.732 s |
| phase06.headless | 5 | 1 | 0 | 0 | 30.480 s |
| phase06.packaged | 1 | 0 | 0 | 0 | 78.537 s |
| gameplay-checks.headless | 6 | 1 | 0 | 0 | 12.459 s |
| gameplay-checks.rendered | 0 | 9 | 0 | 1 | 35.233 s |
| lan-checks.headless | 19 | 1 | 0 | 17 | 409.327 s |
| lan-checks.rendered | 0 | 12 | 0 | 6 | 158.410 s |
| asset-pipeline.headless | 25 | 3 | 0 | 7 | 1606.015 s |
| phase06.inspection | 0 | 2 | 16 | 0 (one inspection process actually ran) | 156.492 s |
| asset-pipeline.rendered | 1 | 0 | 0 | 1 | 124.829 s |
| verification.rules | 0 | 1 (21 of 451 nested) | 0 | 0 | 2397.207 s |
| verification.graph | 1 | 0 | 0 | 0 | 882.333 s |
| verification.engine | 0 | 1 (2 of 22 nested) | 0 | 0 | 291.407 s |
| verification.runner, pins, register, docs | 4 | 0 | 0 | 0 | 70.495 / 104.375 / 79.999 / 66.890 s |
| verification.state | 0 | 1 (1 of 33 nested) | 0 | 0 | 94.419 s |

Report defect: the summary reports `launchCount` 0 for the Phase 6 scenario groups, although they launched real processes. Most per-case `durationMs` values are missing (`NaN`). The final record must take its launch and timing facts from the group logs until the runner reports them.

### Case outcomes and failure history

Passed (66): `basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless`; `phase06.headless.world`, `.start`, `.inventory`, `.combat`, `.lifecycle`; `phase06.packaged`; `gameplay-checks.core.authority`, `.core.input`, `.core.lifecycle`, `.runner.integrity`, `.runner.processes`, `.runner.repeatability`; all 19 `lan-checks` core, network, adapter and runner cases except `core.permissions`; 25 `asset-pipeline` headless cases (source, layouts, animation, appearance, application icon, content relations and census, `hub.source`, packaged expectations and the four text cases); `asset-pipeline.rendered.hub-navigation`; `verification.graph`, `.runner`, `.pins`, `.register` and `.docs`.

The failed and blocked cases are grouped below by observed cause. Each cause cites the original result. Where a cause is inferred, the entry says so.

| # | Cases | Original result | Observed cause |
| --- | --- | --- | --- |
| F1 | `gameplay-checks.rendered.*` (9, including Critical `rendered.tracer`); `lan-checks.rendered.*` (12, including Critical `rendered.walkers`) | `START_ONE_ACTOR`; `RENDERED_DEADLINE ordinary host ready` | These inherited runners launch the unimported source project. `FoundationAppearanceAssets` (added in 06-10) loads atlases through `ResourceLoader` when the world is shown. In the logs this raised `No loader found for resource: res://assets/common/donor-kit.png` (9 times in the gameplay session log). The LAN host then showed "Could not host a session". In Phase 5 both groups passed. The Phase 6 groups import their own copy first and did not hit this |
| F2 | `verification.rules` nested R-46±, R-47±, `rules.generated-callsite-boundary`, `rules.xunit-producer-relocation`, `-seed`, `-bypass`, `-shape`, `-hash` | Fixture `clean.Exit` 1 | Fixture project copies omit `game/foundation/FoundationPublicWorld.cs` (added in 06-14), producing `CS2001`. The `verification.state` nested `state.restore-mutation` fixture build also exited 1, but its error was not extracted and may have the same cause |
| F3 | `verification.rules` nested `ac-08.complete`, R-50+, `rules.godot-callsite-boundary`, `rules.godot-companion-positive`, `rules.godot-companion-negative`, `rules.exemptions`; `gameplay-checks.core.permissions` | `REPOSITORY_SOURCE_HASH src/godot-game/core/CharacterPresentation.cs` | The bound repository source identity for the changed `core/CharacterPresentation.cs` is stale |
| F4 | `verification.rules` nested `edge.rule-03.adjacency`, `rules.generated-callsite-origin`, `rules.suppression-duplicate` | Expected `6a0cf431…ea271`, observed `5ced3273…afab4` | A pinned current asset-pipeline input hash is stale |
| F5 | `verification.rules` nested R-48+ and R-67+ | R-48: 43 violating test methods. R-67: the foundation file inventory differs | New Phase 6 tests and foundation files are not reconciled with the rule inventories |
| F6 | `lan-checks.core.permissions` | `CHILD_EXIT 2` after 4 min 22 s, `CONSUMER_COMPILATION … FoundationHud.cs(12,47): CS0535 IDisposable.Dispose()` | The consumer compilation analyzed by the Phase 3 permission proof no longer matches the changed `FoundationHud` |
| F7 | `verification.engine` nested `engine.generated-origin` (stage `origin-fixed`) and `engine.generated-boundary` (stage `boundary-calls-cohort-0`) | `PRODUCER_STAGE_FAILED` | Not yet diagnosed |
| F8 | `asset-pipeline.export.hub-consumer`, `asset-pipeline.export.portability` | `CHILD_FAILED common.bow managed-publish {"code":1}` | The source snapshot compiled for the common bow export fails with `FoundationCoordinator.cs(481,38): CS0117 'FoundationSession' does not contain 'CreateObserved'` |
| F9 | `asset-pipeline.content.native-permissions` | `NATIVE_PERMISSIONS_DISCOVERY_SELECTION` | The native permission census selection no longer matches the discovered methods. Not yet diagnosed further |
| F10 | `asset-pipeline.heldout.H14`; `.H16`; then blocked `H17`, `H18` and all 14 `UIH.CHARACTER-PREVIEW.*` / `UIH.UI-COLLECTIONS.*` | `evidence.hash is not a function`; `RENDERED_NATIVE_SETTLE … expected "walk-near" observed movement "jump"`; `Scenario reset failed: RENDERED_NATIVE_RESPONSE` | Defects in the Phase 6 inspection driver (`phase06-inspection.cjs`). After H16 the reset failed, which blocked the remaining 16 handoffs. None of the 18 handoffs has an accepted outcome |
| F11 | `phase06.solo.world`, `.movement`, `.inventory`, `.life` (fail); `.stash`, `.combat` (blocked) | `dash is not defined`; `RENDERED_DEADLINE solo panel keeps jump at ground`; `RENDERED_DEADLINE solo inventory-split`; reset `RENDERED_DEADLINE native event solo/27/true` with cleanup `TERMINAL_NORMAL_QUIT solo` | Defects in the solo driver: an undefined helper, then waits that never completed and an Escape reset that never registered. This was the first rendered execution of these drivers |
| F12 | `phase06.lan.population`, `.conflicts`, `.succession` | `ENOENT … ordinary-cleanup.json`; `RENDERED_DEADLINE guest-1 one authority withdrawal and corrected source`; reset and cleanup deadlines for guests 1–3 | Defects in the LAN driver's artifact paths and waits. The four population captures and four conflict captures were taken, but their cases did not pass |
| F13 | `phase06.headless.lan-privacy` | `place: 'Ready' !== 'Applied'` | Intermittent. The same source `17fb851` passed this case in invocations `e0efbd40-dffc-4095-ac07-885719bb58c4` and `a1c80cf3-c78f-415e-95a3-0e0875f2a809` |

Replay one case with `node src/godot-game/tools/game-tests/check.cjs --case <id> --review .local/temp/phase06-review.json`. Replay all failed and blocked cases with `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/ee17949e-45ed-4486-9915-dc0b7029cdf1/summary.json --review FILE`.

### Image identities from run 1

All of these are decoded 1280×720 PNG files. They come from failed cases, so they are diagnostic history, not acceptance evidence.

| Case | Image (relative to the invocation directory) | Bytes | SHA-256 |
| --- | --- | ---: | --- |
| phase06.solo.movement | `62f18c32-…/solo/draw-movement-sprint-1.png` | 52593 | `378440dd587735ef464995a54b4448ec6173640098581f5fe19bf8308f394152` |
| phase06.solo.movement | `62f18c32-…/solo/draw-movement-air-2.png` | 53088 | `eb42fb86c5870899ce526e2a6c75bef12864432a623240e94eb65812ade747f9` |
| phase06.solo.inventory | `62f18c32-…/solo/draw-inventory-equipped-3.png` | 89234 | `32f2a6025f9d49f9c032dc0b8940138d09762025512f1c4c99ae67abc3a81588` |
| phase06.solo.inventory | `62f18c32-…/solo/draw-inventory-nested-4.png` | 98983 | `7c8e54b4c6f0ce1083da6d9ec6feed42f65856788331fc833684796103fa7f5a` |
| phase06.lan.population | `6d406c5e-…/host/draw-population-host-1.png` | 67272 | `54d38ef52ec06fa897f314f76fd37423c3d4eda645d88b0ce3ce908586d08070` |
| phase06.lan.population | `6d406c5e-…/guest-1/draw-population-guest-1-1.png` | 58811 | `39865716b7a471222f1f950399e5b8a9970ea1c4edc80f9e202f2ed9c9be2465` |
| phase06.lan.population | `6d406c5e-…/guest-2/draw-population-guest-2-1.png` | 58634 | `bc912097698c1ba7b6bdef373ba7c5f232061cb8d515f15b73354f3b04d771f4` |
| phase06.lan.population | `6d406c5e-…/guest-3/draw-population-guest-3-1.png` | 58603 | `12c0cf28ff05c49e4a296c9387c42c1867456b65d34c0dc7dab8327f146cd679` |
| phase06.lan.conflicts | `6d406c5e-…/host/draw-conflict-original-host-2.png` | 70475 | `7653716d2c0f64a70bcf974eaa91aadd3857cc77bd3433fc15adb359fb797a9d` |
| phase06.lan.conflicts | `6d406c5e-…/guest-1/draw-conflict-original-guest-1-2.png` | 113458 | `3172913c1039802880b7113639b1d07a2e15972007c688dd6726f676b2caf106` |
| phase06.lan.conflicts | `6d406c5e-…/guest-2/draw-conflict-original-guest-2-2.png` | 112414 | `9eeb2f13df6fd58fe88a4dee1a3241c9f14627648c32b4d148618e2acc500b59` |
| phase06.lan.conflicts | `6d406c5e-…/guest-3/draw-conflict-original-guest-3-2.png` | 112522 | `f2396d334d93d40c76b67a97b7bb1f91cb6b7b831e8765bd8049b5f27bdb81dd` |

The full directory names are `62f18c32-928d-407a-b1e3-6e9d1680f8e1` (solo) and `6d406c5e-0500-4c50-9b1e-d800ddc95f38` (LAN). The P1–P4 hub captures are in asset-pipeline run `873a3da6-6d7d-47f0-8583-f0b7f512193e/hub/`, with `rendered.hub-smoke-source-details.png` SHA-256 `dc3fbb9e63de48aee0dad832b16b490ccf3fee12fa7b744d93738d39291e5ac2`. They stay pending review.

### Qualitative findings from run 1 (diagnostic, not accepted)

These are observations from two of the captures, not acceptance judgments. The final run must repeat the review on its own captures.

- `draw-inventory-equipped-3.png`: Equipment item icons cover their slot labels ("Boots", "Torso clothing", "Legs", "Body armor"). Every carried container still shows an "Opening inventory…" row. The top-right help text runs past the panel's top edge and is cut off ("Rest is unsafe with an enemy nearby"). The hotbar slots truncate "Empty" to "Em".
- `draw-population-host-1.png`: The host roster reads "Hosting · 4/4 players". All four survivors stand at the same spot, so only one body sprite is visible under the stacked P1–P4 labels. Every roster name is "Player 1". The hotbar truncation repeats.
- P1–P4 image review was not performed. The objective run did not pass, so these judgments would not be credited.

### Records not yet produced

- Focused rerun of the failed and blocked cases on repaired, re-reviewed source.
- A fresh full run of the selected set on that source, with all 18 handoff outcomes and P1–P4 judgments.

## Run 2: focused repair rerun

These focused results are diagnostic. They are not the phase's final pass, and no case below receives Phase 6 credit from them. The P1–P4 judgments, the solo and four-role image judgments and the 18 handoff judgments stay pending for 06-15. Run 1 above is unchanged. The `.local/runs` artifacts are kept; 06-15 owns their cleanup after its final record.

| Field | Value |
| --- | --- |
| Invocation | `a0e0ad44-adde-4344-b584-75e7f99bc5e3` |
| Newly affected invocation | `3c8b5fa1-1391-4c1d-9bfa-c43a1afdfe85` |
| Tested revision | `987e12029ea68964cc048e912ab70f5538b11ebe` (clean worktree, `sourceChanged` false in both reports) |
| Review record | `.local/temp/phase06-review.json`: revision `987e12029ea68964cc048e912ab70f5538b11ebe`, reviewed source `c2d24563389c22628deb301dda4f4d2a8e791997`, reviewer "gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth; did not author the repairs or any earlier review in 06-REVIEW.md)", status `clean`. Between the reviewed source and the tested revision, only `.planning/` paths changed (`.planning/ROADMAP.md`, `.planning/STATE.md`, `06-24-SUMMARY.md`, `06-REVIEW.md`) |
| Repaired range | `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d..c2d24563389c22628deb301dda4f4d2a8e791997` |
| Commands | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/ee17949e-45ed-4486-9915-dc0b7029cdf1/summary.json --review .local/temp/phase06-review.json`, then `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.rendered.hub-navigation --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop at 1280×720 logical (3840×2160 physical at 288 DPI); each game client measured 1280×720 physical pixels; PowerShell 7 (`pwsh`) on PATH for the run only |
| Timing | `--failed`: started `2026-11-27T16:42:44.383Z`, finished `2026-11-27T19:06:22.917Z` (8618.534 s). `--case`: started `2026-11-27T19:07:00.399Z`, finished `2026-11-27T19:09:24.462Z` (144.063 s) |
| Status | `--failed`: `fail`, 28 passed, 13 failed, 16 blocked of 57. `--case`: `needs_review`, 1 passed, 0 failed, 0 blocked of 1, with P1–P4 pending review |
| Selection | `--failed` selected all 57 run-1 failed and blocked cases (`repairOf` `ee17949e-45ed-4486-9915-dc0b7029cdf1`); the three verification groups were narrowed to their failed members (21, 2 and 1 nested). `--case` selected the newly affected case below |

### Newly affected selection

The selection used the read-only catalog `select()` in phase-end mode for phase 6, with base `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` and the 101 paths changed up to the tested revision. It selected 119 cases, 49 of them tier 3. Tier-3 rows whose reason is "declared input changed" or "affected by …" were kept, and the 57 run-1 failed and blocked ids were removed. One case remains:

- `asset-pipeline.rendered.hub-navigation`: affected by inspection, asset-rendered (it passed in run 1).

Newly affected rendered cases: `asset-pipeline.rendered.hub-navigation`

### Groups

| Invocation | Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `a0e0ad44` | phase06.solo | 3 | 3 | 0 | 1 | 61.269 s |
| `a0e0ad44` | phase06.lan | 1 | 2 | 0 | 4 | 46.854 s |
| `a0e0ad44` | phase06.headless | 1 | 0 | 0 | 4 | 24.488 s |
| `a0e0ad44` | gameplay-checks.headless | 1 | 0 | 0 | 0 | 1015.587 s |
| `a0e0ad44` | gameplay-checks.rendered | 7 | 2 | 0 | 1 | 230.052 s |
| `a0e0ad44` | lan-checks.headless | 1 | 0 | 0 | 0 | 261.833 s |
| `a0e0ad44` | lan-checks.rendered | 8 | 4 | 0 | 14 | 138.536 s |
| `a0e0ad44` | asset-pipeline.headless | 3 | 0 | 0 | 0 | 4069.849 s |
| `a0e0ad44` | phase06.inspection | 0 | 2 | 16 | 1 | 62.510 s |
| `a0e0ad44` | verification.rules | 1 (21 of 21 nested) | 0 | 0 | 0 | 1884.573 s |
| `a0e0ad44` | verification.engine | 1 (2 of 2 nested) | 0 | 0 | 0 | 777.028 s |
| `a0e0ad44` | verification.state | 1 (1 of 1 nested) | 0 | 0 | 0 | 26.827 s |
| `3c8b5fa1` | asset-pipeline.rendered | 1 | 0 | 0 | 1 | 123.942 s |

The report now records launch counts and per-case durations for the Phase 6 scenario groups (the run-1 report defect). Cases run by an inherited suite still report `durationMs` 0, and their time is in the group wall time.

### Case outcomes

Passed in `a0e0ad44` (28): `phase06.solo.world` (1.134 s), `phase06.solo.movement` (2.442 s), `phase06.solo.life` (3.165 s), `phase06.lan.succession` (5.476 s), `phase06.headless.lan-privacy` (12.600 s), `gameplay-checks.core.permissions`, `gameplay-checks.rendered.tracer` (Critical), `gameplay-checks.rendered.menu`, `gameplay-checks.rendered.directions`, `gameplay-checks.rendered.distance`, `gameplay-checks.rendered.world`, `gameplay-checks.rendered.lifecycle`, `gameplay-checks.rendered.quit`, `lan-checks.core.permissions`, `lan-checks.rendered.entry`, `lan-checks.rendered.browser`, `lan-checks.rendered.join-errors`, `lan-checks.rendered.profiles`, `lan-checks.rendered.focus`, `lan-checks.rendered.admission`, `lan-checks.rendered.guest-lifecycle`, `lan-checks.rendered.host-loss`, `asset-pipeline.content.native-permissions` (3921.853 s), `asset-pipeline.export.hub-consumer` (46.669 s), `asset-pipeline.export.portability` (100.971 s), `verification.rules`, `verification.engine`, `verification.state`.

Passed in `3c8b5fa1` (1): `asset-pipeline.rendered.hub-navigation`, with P1–P4 pending review.

Failed and blocked in `a0e0ad44`. Evidence paths are relative to `.local/runs/game-tests/a0e0ad44-adde-4344-b584-75e7f99bc5e3/`. Where a cause is inferred rather than proven, the entry says so.

| # | Case | Outcome | Original message | Evidence | Observed cause |
| --- | --- | --- | --- | --- | --- |
| R2-1 | `phase06.solo.inventory` | fail (12.201 s) | `RENDERED_DEADLINE solo inventory-equipped` | `child-83a54bf4-cf45-4d28-89f8-73a9bdeb7899.json`; `de3bd518-7676-427b-a421-01e5f88568cb/solo/draws.ndjson` | Proven symptom: from draw 211 to 934 (about 12 s) the open workspace shows "Opening inventory…" for all three carried storage items, so `settledView` never holds. The observed readback carries the `own.1`, `own.2` and `own.3` views with epoch 1 and token 0 for the whole span. The cause inside the workspace is not yet proven |
| R2-2 | `phase06.solo.stash` | fail (13.073 s) | `RENDERED_DEADLINE solo stash-withdrawal` | as R2-1, plus `native-input-19312.json` records 53 to 55 | Proven: the Ctrl-click on the center of `Item_25` (IT-01, 100 money) at client (840, 260) submitted no request. `runAction.sequence` stays 7 ("browse", "Ready") from draw 988 until the inventory closes at draw 1709. The cause is not proven |
| R2-3 | `phase06.solo.combat` | fail (12.095 s) | `RENDERED_DEADLINE solo combat-ready` | as R2-1 | Proven: `draw.crosshair` is false in all 2619 solo draws. `FoundationDrawObserver.cs:75` reads `_root.GetNodeOrNull<Node2D>("Aim")`, but `FoundationWorldInput.cs:44-45` adds the `Aim` node under the `WorldInput` surface, not under the root, so the observer can never report it. `ArrowReady`, the IT-02 quantity and the HUD were satisfied from draw 1717 |
| R2-4 | `phase06.lan.population` | fail (1.669 s) | `DRIVER_ACK {"nonce":"9a73dc35-1f52-4795-bf90-af39b358ec06","ok":false,"error":"DRIVER_MOUSE_POINT_NOT_OWNED","sequence":13,"observedAfter":"3001889300822100"}` | `child-04863267-e9ed-4606-bbce-eb314440f8ab.json`; `9a73dc35-1f52-4795-bf90-af39b358ec06/native-input-20080.json` | A window of another process covered the guest-2 client point at sequence 13. Inferred: an overlapping window on the desktop (see R2-8) |
| R2-5 | `phase06.lan.conflicts` | fail (18.086 s) | `SUBJECT_TIMEOUT one authority withdrawal` | as R2-4, records 64 to 67 | Proven: guest-1 held Ctrl for 78 ms, moved the pointer and clicked the center of `Item_25` at (840, 260), then released Ctrl. No quick request followed. This is the same failure as R2-2, now reproduced with Ctrl held across frames, which rules out the 06-22 "ordering within one input burst" explanation |
| R2-6 | `gameplay-checks.rendered.focus` | fail | `INPUT_EXIT 1: SINK_POINT_NOT_OWNED` (windows-input.ps1:112) | `child-8f882aba-745e-4639-92ad-d9f4f2a86272.json` | The topmost focus sink did not become foreground after `Activate`, and another window covered its caption point. Inferred: an external window held the foreground (see R2-8) |
| R2-7 | `gameplay-checks.rendered.resources` | fail | `UNDECLARED_RESOURCE assets/ui/InspectionTheme.tres` | as R2-6 | Proven: `gameplay-checks/rendered.cjs:366` requires every `res://` literal in `foundation/*.cs` and `*.tscn` to name a foundation file. `FoundationInventoryArt.cs:31` loads `res://assets/ui/InspectionTheme.tres`. Run 1 hid this behind F1 |
| R2-8 | `lan-checks.rendered.moving-join`, `lan-checks.rendered.walkers` (Critical), `lan-checks.rendered.timing` | fail | `DRIVER_ACK {"nonce":"65c172ab-5d2b-405d-9d26-37b39bf07052","ok":false,"error":"DRIVER_MOUSE_POINT_NOT_OWNED","sequence":4,…}` (moving-join), `…"sequence":24,…` (walkers), `…"sequence":60,…` (timing) | `65c172ab-5d2b-405d-9d26-37b39bf07052/rendered.moving-join.failure.log`, `rendered.walkers.failure.log`, `rendered.timing.failure.log`, `summary.json` | Another process's window was on top at the owned click point. No launch passes a window position, so the peer windows probably open at the same centered position and overlap. Inferred: an external foreground holder (R2-10 proves one) blocked the driver's foreground acquisition |
| R2-9 | `lan-checks.rendered.host-end` | fail | `DRIVER_ACK {"nonce":"65c172ab-5d2b-405d-9d26-37b39bf07052","ok":false,"error":"DRIVER_FOCUS_POINT_NOT_OWNED target=5835174 actual=40308046 point=1450,617","sequence":1,"observedAfter":"3003577613937900"}` | `65c172ab-5d2b-405d-9d26-37b39bf07052/rendered.host-end.failure.log` | The host caption point (1450, 617) belonged to window 40308046, which no longer exists after the run. Same inferred cause as R2-8 |
| R2-10 | `asset-pipeline.heldout.H14` | fail (12.817 s) | `RENDERED_HELPER_EXIT 1 #< CLIXML …OWNED_FOCUS_UNACKNOWLEDGED expectedWindow=9045448 expectedPid=34188 actualWindow=58984652 actualPid=32484` (windows-input.ps1:71; CLIXML progress records elided) | `child-f8be179e-8972-4632-a34f-0dbd8e86241a.json`; `7c4a677c-5883-49e5-9cc8-9ae81f5c7451/asset-pipeline.heldout.H14-reset.json` | Proven environmental: after the run, window 58984652 is the maximized main window of the Claude desktop app (`Claude.exe`, pid 32484, class `Chrome_WidgetWin_1`, covering the whole display). It held the foreground when the inspection game expected it |
| R2-11 | `asset-pipeline.heldout.H16`, `asset-pipeline.heldout.H17`, `asset-pipeline.heldout.H18`, `asset-pipeline.UIH.CHARACTER-PREVIEW.empty`, `asset-pipeline.UIH.CHARACTER-PREVIEW.loading`, `asset-pipeline.UIH.CHARACTER-PREVIEW.error`, `asset-pipeline.UIH.CHARACTER-PREVIEW.partial`, `asset-pipeline.UIH.CHARACTER-PREVIEW.overflow`, `asset-pipeline.UIH.CHARACTER-PREVIEW.long-text`, `asset-pipeline.UIH.UI-COLLECTIONS.empty`, `asset-pipeline.UIH.UI-COLLECTIONS.loading`, `asset-pipeline.UIH.UI-COLLECTIONS.error`, `asset-pipeline.UIH.UI-COLLECTIONS.populated`, `asset-pipeline.UIH.UI-COLLECTIONS.partial`, `asset-pipeline.UIH.UI-COLLECTIONS.overflow`, `asset-pipeline.UIH.UI-COLLECTIONS.zero-one-many` | blocked (16) | `Scenario reset failed: INSPECTION_RESET_BASELINE asset-pipeline.heldout.H14: RENDERED_HELPER_EXIT 1 #< CLIXML …` | `child-f8be179e-8972-4632-a34f-0dbd8e86241a.json` | The reset after R2-10 failed, so none of these handoffs ran |
| R2-12 | `asset-pipeline.UIH.UI-COLLECTIONS.long-text` | fail | Same reset message as R2-11 | as R2-11 | Same cause as R2-11. The runner reports this last case as `fail`, not `blocked` |

What 06-24 left for this run to prove on screen:

- **The `clipped` field in a real rendered draw.** All 2619 solo draws report `clipped: false` for every observed control. No rendered draw has yet shown the field set. The stash image `draw-stash-first-6.png` shows overlapping controls ("Next" covers "Go to page", and the page field covers "Previous"). These are overlaps between controls, not text clipped inside its own control, so they do not test the field.
- **The cause of the 06-22 guest-1 Ctrl-click.** Still not proven, but narrowed. The click lands on the center of the money cell (draw positions are control centers), and Ctrl was held for 78 ms in the LAN case, so neither the coordinate nor the ordering within one burst explains it. The withdrawal also fails in solo (R2-2 and R2-5).
- **The near-successor smooth handover.** `phase06.lan.succession` passed, so its handover predicate held on gap-free spans in this run.

### Image identities from run 2

All images are decoded 1280×720 PNG files. They are diagnostic history, not acceptance evidence. Paths are relative to `.local/runs/game-tests/a0e0ad44-adde-4344-b584-75e7f99bc5e3/`.

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-world-walked-1.png` | 51349 | `f629752c2faad70f0c4a2be7c86557b1131fc3986bbb9ace43a3378fd7aa6730` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-movement-sprint-2.png` | 51922 | `e58b28e871d37d2f981dabe6e2a58b911dd292f929950a57d8e51f6ef13ddf52` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-movement-air-3.png` | 52329 | `5e64a58e67182b3ac5edcb7621eeb587d4e668aea0c9f7482bb3496dbccdb4d1` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-nearby-outline-0-4.png` | 106494 | `23e7902b95d1eb858084e71bae5dc493aa15fc85f3c26a59a4fd2e5565fd47b2` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-nearby-outline-1-5.png` | 108696 | `83a7238b5fa3f1c24aef78b4d56a6d48942fb74afe9bbdea8d188d9a9f744d10` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-stash-first-6.png` | 106038 | `aa7392ab62ce9766cd806f534f79e68c2873e10f38f439e60b4020ad3637dfeb` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-stash-next-7.png` | 94534 | `30638429b7dda35871b55c55d071570e9b46ac76783cb56bf19c20e77a9e80c5` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-life-death-8.png` | 31144 | `3b7da4b0de54a9b6e6f26275a00d88b2f5d33485771a9503b21ca0a34e77ef20` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-life-ready-9.png` | 27245 | `1294396fce925fbb3617fe97df9a2427306a82be54b14c0e1c07abfa90ee06a0` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-life-transfer-10.png` | 54697 | `6199c3552caadddcab4063b6acfeb85be2ac56ad26b3437259b8a5ac28ca020a` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-life-cleanup-11.png` | 54697 | `6199c3552caadddcab4063b6acfeb85be2ac56ad26b3437259b8a5ac28ca020a` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-life-distant-death-12.png` | 27552 | `14c9a0bdbd82c07aa15ceb3bea10355d174f8af2bc95e5c6101dfa5086ec52d1` |
| `de3bd518-7676-427b-a421-01e5f88568cb/solo/draw-life-distant-cut-13.png` | 54640 | `74d2a6190d63c4029d1d71f7cf29c36498030149c87731304d277cad2fd90708` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-conflict-original-host-1.png` | 70393 | `2c9befbb9b1144c86b9178fd25931f22c9de57006b61b1381d79dd34615c7fdb` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/guest-1/draw-conflict-original-guest-1-1.png` | 116108 | `5ceec130acc6736aaf3d647bfad68bc779b17429c33b374c91c6fc7fd1dfcac3` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/guest-2/draw-conflict-original-guest-2-1.png` | 115505 | `d229560a4d11b6c209abe540e79d54c62475473cf2bad0d6c10fb025a8f296f2` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/guest-3/draw-conflict-original-guest-3-1.png` | 115348 | `8d3049b81700771e7137c69e737d249e0e4eaf7df909df275ca88f67453cf385` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-death-2.png` | 57305 | `587c5826720bff9bb81c1a2f014abe636a353cfb86424940ca8f67dd564f86bf` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-next-3.png` | 55693 | `34fbc58e6c0a7797cbad9b3e5ee0bdb378486cc2bf355d77bbf328f0f3b12183` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-previous-4.png` | 55938 | `37a5ece3ef9879690ebdcd4b1f7f1a8872b240622ffcc65aa68436742f482683` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-chosen-5.png` | 54792 | `700f38d736b66a55b964e755d59571196b62e8b29822248248093a1d4b931721` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-lost-6.png` | 51928 | `a9672c63a895e5a7ad550d9ecae17acaeb0f8a3dffc9ba068945cb4d3c478955` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-transfer-7.png` | 76220 | `e2088930f8a2212150ba9a71f420cf8180a4180e16ab0a150e7c4ef5ab3698eb` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/host/draw-succession-current-host-8.png` | 76318 | `ef9ab2128884f79ca00cde21c1c63d32cf26d45f75e8d27095eb2f88e6ac3686` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/guest-1/draw-succession-current-guest-1-2.png` | 63351 | `9b5f0a8dc6a9015af7e3117bc5970e0bc09364fd11b951dbb525f6841560c9c0` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/guest-2/draw-succession-current-guest-2-2.png` | 63338 | `4a7d5e055cdf7999eecdcb2f38f1fc755c439ee8d5775ddf09cc2e8dd4ac3f23` |
| `9a73dc35-1f52-4795-bf90-af39b358ec06/guest-3/draw-succession-current-guest-3-2.png` | 63410 | `0d640d5fac8506723680ecd5772ee1f7ccf221a38dfd8ce2103b3f869c4b1f48` |

The 42 inherited lan-checks captures are under `65c172ab-5d2b-405d-9d26-37b39bf07052/G2/` and `G3/`, and each case's `summary.json` lists them with their hashes. The P1–P4 hub captures of `3c8b5fa1` are in asset-pipeline run `1d94dc06-8ee4-4a02-9fd7-5817dff48c47/hub/`. Among them, `rendered.hub-smoke-source-details.png` is 145345 bytes with SHA-256 `a72acfec1066dfa579da4844b30e613db04d805a0a946c85eedb42588c4874e3`, and `rendered.hub-smoke-death-retired.png` is 79490 bytes with SHA-256 `174ece820527acabaac1cf103d19d9538f42bb9769b7c950d0d132649d74337e`. They stay pending review.

### Run 2 outcome

Run 2 did not pass: 13 failed and 16 blocked in `a0e0ad44`. No repair is made in this record. Each repair round goes to a fresh executor and a fresh independent reviewer, and is appended here as Run 2a, 2b and so on. The fresh full selected-set run stays with 06-15.

## Run 2a: focused attempt after repair rounds 1–2

These focused results are diagnostic. They are not the phase's final pass, and no case below receives Phase 6 credit from them. The P1–P4 judgments, the solo and four-role image judgments and the 18 handoff judgments stay pending for 06-15. Run 1 and Run 2 above are unchanged. The `.local/runs` artifacts are kept; 06-15 owns their cleanup after its final record.

| Field | Value |
| --- | --- |
| Invocation | `335e06c4-0187-48d8-8fd5-22b53a472f2a` |
| Newly affected invocation | `13ecb196-ae48-4628-8930-c98adb93a4d1` |
| Tested revision | `2e7e176f094f858d648b3d48c1a9532126376e48` (clean worktree, `sourceChanged` false in both reports) |
| Review record | `.local/temp/phase06-review.json`: revision `2e7e176f094f858d648b3d48c1a9532126376e48`, reviewed source `f0890cab1a02f80371a8dc52a8fc67fbb0ce8fe6`, reviewer "gsd-code-reviewer (fresh and independent; spawned by the /gsd-code-review workflow at deep depth; did not author the repairs); RR-06..08 accepted by the orchestrator", status `clean`, reviewed range `a9ac95f..f0890cab1a02f80371a8dc52a8fc67fbb0ce8fe6`. Between the reviewed source and the tested revision, only `.planning/phases/06-survivors-inventory-and-combat/06-REVIEW.md` changed (the RR repair review and the orchestrator acceptance of RR-06 to RR-08) |
| Repaired range | `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d..f0890cab1a02f80371a8dc52a8fc67fbb0ce8fe6` (repair rounds 1 and 2) |
| Commands | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/ee17949e-45ed-4486-9915-dc0b7029cdf1/summary.json --review .local/temp/phase06-review.json`, then `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.rendered.hub-navigation --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop at 1280×720 logical (3840×2160 physical); each game client measured 1280×720 physical pixels; PowerShell 7 (`pwsh`) on PATH for the run only. The Claude desktop app was minimized for the whole run. A read-only watcher logged every foreground change (`.local/temp/06-25-r2a-foreground.log`): the foreground passed only between the owned Godot clients, the drivers' own focus sink windows, the Windows desktop (`explorer` `Progman`/`Shell_TrayWnd`) and Idle. No other process took the foreground. MSI Afterburner with RTSS and the AMD Radeon overlay (`amdow`) were running; their performance overlay is drawn into the captures (top-right GPU/CPU/RAM/FPS block). No user window was minimized or closed |
| Timing | `--failed`: started `2026-11-28T03:29:08.560Z`, finished `2026-11-28T06:09:42.151Z` (9633.591 s). `--case`: started `2026-11-28T06:10:13.073Z`, finished `2026-11-28T06:12:38.234Z` (145.161 s) |
| Status | `--failed`: `fail`, 27 passed, 28 failed, 2 blocked of 57. `--case`: `needs_review`, 1 passed, 0 failed, 0 blocked of 1, with P1–P4 pending review |
| Selection | `--failed` selected all 57 run-1 failed and blocked cases (`repairOf` `ee17949e-45ed-4486-9915-dc0b7029cdf1`); the three verification groups were narrowed to their failed members (21, 2 and 1 nested). `--case` selected the newly affected case below |

### Newly affected selection

The selection was recomputed after both repair rounds with the read-only catalog `select()` in phase-end mode for phase 6, with base `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` and the 106 paths changed up to the tested revision. It selected 121 cases. Tier-3 rows whose reason is "declared input changed" or "affected by …" were kept, and the 57 run-1 failed and blocked ids were removed. One case remains, the same as in Run 2:

- `asset-pipeline.rendered.hub-navigation`: affected by inspection, asset-rendered (it passed in run 1 and in Run 2).

Newly affected rendered cases: `asset-pipeline.rendered.hub-navigation`

### Groups

| Invocation | Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `335e06c4` | phase06.solo | 0 | 4 | 2 | 1 | 52.267 s |
| `335e06c4` | phase06.lan | 2 | 1 | 0 | 4 | 32.296 s |
| `335e06c4` | phase06.headless | 1 | 0 | 0 | 4 | 24.584 s |
| `335e06c4` | gameplay-checks.headless | 1 | 0 | 0 | 0 | 1025.632 s |
| `335e06c4` | gameplay-checks.rendered | 8 | 1 | 0 | 1 | 229.317 s |
| `335e06c4` | lan-checks.headless | 1 | 0 | 0 | 0 | 266.339 s |
| `335e06c4` | lan-checks.rendered | 8 | 4 | 0 | 14 | 138.652 s |
| `335e06c4` | asset-pipeline.headless | 3 | 0 | 0 | 0 | 4094.678 s |
| `335e06c4` | phase06.inspection | 0 | 18 | 0 | 1 | 1049.298 s |
| `335e06c4` | verification.rules | 1 (21 of 21 nested) | 0 | 0 | 0 | 1889.587 s |
| `335e06c4` | verification.engine | 1 (2 of 2 nested) | 0 | 0 | 0 | 783.270 s |
| `335e06c4` | verification.state | 1 (1 of 1 nested) | 0 | 0 | 0 | 28.159 s |
| `13ecb196` | asset-pipeline.rendered | 1 | 0 | 0 | 1 | 124.114 s |

Cases run by an inherited suite still report `durationMs` 0; their time is in the group wall time.

### Case outcomes

Passed in `335e06c4` (27): `phase06.lan.conflicts` (4.590 s), `phase06.lan.succession` (5.417 s), `phase06.headless.lan-privacy` (12.701 s), `gameplay-checks.core.permissions`, `gameplay-checks.rendered.tracer` (Critical), `gameplay-checks.rendered.menu`, `gameplay-checks.rendered.directions`, `gameplay-checks.rendered.distance`, `gameplay-checks.rendered.world`, `gameplay-checks.rendered.lifecycle`, `gameplay-checks.rendered.quit`, `gameplay-checks.rendered.resources`, `lan-checks.core.permissions`, `lan-checks.rendered.entry`, `lan-checks.rendered.browser`, `lan-checks.rendered.join-errors`, `lan-checks.rendered.profiles`, `lan-checks.rendered.focus`, `lan-checks.rendered.admission`, `lan-checks.rendered.guest-lifecycle`, `lan-checks.rendered.host-loss`, `asset-pipeline.content.native-permissions` (3946.133 s), `asset-pipeline.export.hub-consumer` (46.798 s), `asset-pipeline.export.portability` (101.402 s), `verification.rules`, `verification.engine`, `verification.state`.

Compared with Run 2, `phase06.lan.conflicts` and `gameplay-checks.rendered.resources` now pass. `phase06.solo.world` and `phase06.solo.movement` passed their own steps but are reported failed through the solo group cleanup (R2a-1).

Passed in `13ecb196` (1): `asset-pipeline.rendered.hub-navigation`, with P1–P4 pending review.

Failed and blocked in `335e06c4`. Evidence paths are relative to `.local/runs/game-tests/335e06c4-0187-48d8-8fd5-22b53a472f2a/`. Where a cause is inferred rather than proven, the entry says so.

| # | Case | Outcome | Original message | Evidence | Observed cause |
| --- | --- | --- | --- | --- | --- |
| R2a-1 | `phase06.solo.inventory` | fail (12.915 s) | `RENDERED_DEADLINE solo exact integral split preserves source identity` | `child-79ab3af2-d338-4c8a-bf7b-18b73aca92b8.json`; `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/console.log` lines 4–16; `…/solo/draws.ndjson` | Proven: the game threw `System.InvalidOperationException: The requested operation requires an element of type 'Number', but the target element has type 'Null'` in `FoundationInventoryWorkspace.PointerRelease` (`FoundationInventoryWorkspace.Input.cs:124`). An own-inventory `place` or `merge` request carries `Token = null` (`FoundationInventoryInteraction.cs:464-467` returns `null` when the drag is not external), and `TryGetProperty("Token")` succeeds on the JSON null, so `token.GetInt64()` throws. The release after "Move quantity" therefore never sent the split and never retired the placement preview. The line dates from 80d1485, before run 1; no earlier on-screen run reached a pointer drop |
| R2a-2 | `phase06.solo.stash`, `phase06.solo.combat` | blocked | `Scenario reset failed: solo Escape acknowledged without its D-14 effect "cancel drag or split preview": RENDERED_DEADLINE solo Escape effect cancel drag or split preview` | as R2a-1 | Same cause as R2a-1: the preview left behind by the exception stayed visible, so the D-14 Escape step could not observe it cancelled. The stash Ctrl-click did not run |
| R2a-3 | `phase06.solo.life` | fail | Same reset message as R2a-2, then `Owned scenario cleanup failed: … 'TERMINAL_NORMAL_QUIT solo'` | as R2a-1 | Same cause as R2a-1. The native `ERROR:` line in the console also fails the ordinary cleanup assertion (`phase06-headless.cjs:130-131`) |
| R2a-4 | `phase06.solo.world`, `phase06.solo.movement` | fail (1.124 s, 2.396 s) | `ENOENT: no such file or directory, lstat '…\0cef6c79-e7d9-4538-a81c-88232e65421d\ordinary-cleanup.json'` | `0cef6c79-e7d9-4538-a81c-88232e65421d/results.json`, `phase06.solo.world.json`, `phase06.solo.movement.json` | Proven collateral of R2a-1: both cases wrote their evidence, but every case lists the group's `ordinary-cleanup.json` (`phase06-headless.cjs:160-161`), which is written only after an ordinary Quit (`:139-148`). The failed cleanup left it missing |
| R2a-5 | `phase06.lan.population` | fail (1.656 s) | `DRIVER_ACK {"nonce":"128e5f25-aefc-4d1b-bd23-32b781185954","ok":false,"error":"DRIVER_MOUSE_POINT_NOT_OWNED","sequence":13,"observedAfter":"3040664764485100"}` | `child-4593ca34-bd68-4448-8eb4-8be229f8d137.json`; `128e5f25-aefc-4d1b-bd23-32b781185954/native-input-3548.json` records 11–14 | Proven symptom: guest-2 (pid 32928, window 127666716) was acknowledged as foreground at sequence 12, and the click on its `Menu/Join` at sequence 13 found another process's window at the point. This is the same case and the same sequence as R2-4, while the foreground log shows no external process. Inferred: an owned peer window, or a hit-testable overlay window, lies over the foreground client (see R2a-7) |
| R2a-6 | `gameplay-checks.rendered.focus` | fail (2.839 s) | `INPUT_EXIT 1: SINK_POINT_NOT_OWNED` (`gameplay-checks/windows-input.ps1:112`) | `child-f447bccf-7d55-45b6-84e1-3ede1a302d2e.json` | The topmost focus sink was not foreground after `Activate`, and its caption point belonged to another window. Same failure as R2-6, now without any external foreground holder. Not proven which window covered the point: since the sink is topmost, only another topmost window can cover it (candidates: the taskbar or the AMD overlay window) |
| R2a-7 | `lan-checks.rendered.moving-join`, `lan-checks.rendered.walkers` (Critical), `lan-checks.rendered.timing` | fail | `DRIVER_ACK {"nonce":"ac2ede97-e39d-4474-a815-8b77df7da101","ok":false,"error":"DRIVER_MOUSE_POINT_NOT_OWNED","sequence":4,…}` (moving-join), `…"sequence":24,…` (walkers), `…"sequence":60,…` (timing) | `ac2ede97-e39d-4474-a815-8b77df7da101/rendered.moving-join.failure.log`, `rendered.walkers.failure.log`, `rendered.timing.failure.log`, `summary.json` | Same sequences as R2-8 in Run 2, so the failure is deterministic, not an external window. No peer launch passes a window position (`lan-checks/network.cjs:56`), so the four 1280×720 clients open at the same place and overlap. Inferred: an owned peer window stays above the client the driver focused |
| R2a-8 | `lan-checks.rendered.host-end` | fail | `DRIVER_ACK {"nonce":"ac2ede97-e39d-4474-a815-8b77df7da101","ok":false,"error":"DRIVER_FOCUS_POINT_NOT_OWNED target=6620682 actual=86183602 point=1450,617","sequence":1,"observedAfter":"3042352655480000"}` | `ac2ede97-e39d-4474-a815-8b77df7da101/rendered.host-end.failure.log` | Proven: the foreground log maps window 6620682 to Godot pid 13072 and window 86183602 to Godot pid 23876, both owned lan-checks clients. An owned peer window covered the host caption point (1450, 617), the same point as R2-9. This refutes Run 2's external-window inference for this case |
| R2a-9 | `asset-pipeline.heldout.H14`, `asset-pipeline.heldout.H18` | fail (82.765 s, 58.796 s) | `INSPECTION_SCROLL_REQUIRED /root/Inspection/Shell/Workspace/Preview/Surface/Current/Character/Controls/Slots/left/Select` | `child-3dc43da2-3749-4873-9f24-e0250566e744.json`; `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H14-*` | Proven symptom: 20 scrollbar track clicks (`asset-pipeline/scenarios.cjs:1273-1285`) never brought the `left` equipment-slot selector into the 320-pixel `Character/Controls` scroll view. Earlier selectors further down (`Ammunition`, `BowSubject` in H14) were reached. Not proven: the failing reveal must scroll upward, so the upward page click at track offset 12 px does not take effect, or the container's `FollowFocus = true` (`CharacterPreview.cs:188-193`) scrolls back to the still-focused selector below |
| R2a-10 | `asset-pipeline.heldout.H17` | fail (82.475 s) | `RENDERED_NATIVE_SETTLE …/ResourcePreview.metadata/resource_view expected "current death" observed "{\"id\":\"CH-13\",\"state\":\"persistent corpse\",…\"controller\":\"CorpsePreview\",…}" \| …/Art/Corpse.metadata/appearance expected 1 …` | `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-explicit-death-input.json`, `…-explicit-death-failed-settle.json` | Proven symptom: the State option click at (900, 645), two Down taps and Enter were all acknowledged, but the corpse stayed in `persistent corpse`. The same `choose` helper works for character selectors in the same case. Not proven: whether the popup opened, or whether the item list read from `popup/item_*` matched the rebuilt State control |
| R2a-11 | `asset-pipeline.UIH.UI-COLLECTIONS.empty`, `.loading`, `.error`, `.populated`, `.partial`, `.overflow`, `.zero-one-many` | fail | `RENDERED_NATIVE_SETTLE …/ResourcePreview.metadata/resource_view expected "InventoryLayouts" observed "{\"id\":\"UI-12\",\"state\":\"inventory.broken\",…\"controller\":\"Source-bound UI presenter\",…}"` | `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.*` | Proven scenario defect: `phase06-inspection.cjs:383,393` checks `view('controller', 'InventoryLayouts')`, and `view` reads `ResourcePreview` `metadata/resource_view` (`:102`). That metadata names a UI resource's controller `Source-bound UI presenter` (`IdentityKit.cs:1213`). `InventoryLayouts` is written only to the `Surface` `ui_library` metadata (`IdentityKit.cs:856-859`). The state (`inventory.broken`) matched |
| R2a-12 | `asset-pipeline.UIH.UI-COLLECTIONS.long-text` | fail | `RENDERED_GROUP_DEADLINE`, then `Owned scenario cleanup failed: EVIDENCE_PROCESS inspection-hub` | as R2a-11 | The group budget ran out after the earlier failures. The hub process then did not reach an ordinary end. Not separately diagnosed |
| R2a-13 | `asset-pipeline.heldout.H16`, `asset-pipeline.UIH.CHARACTER-PREVIEW.empty`, `.loading`, `.error`, `.partial`, `.overflow`, `.long-text` | fail | `ENOENT: no such file or directory, lstat '…\d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a\inspection-cleanup.json'` | `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/results.json` and the cases' own `.json` records | Proven collateral of R2a-12: these seven cases completed their own steps and images, but they list the group's `inspection-cleanup.json`, which the failed cleanup never wrote |

Shared root causes: R2a-1 to R2a-4 (6 cases) are one game defect. R2a-11 to R2a-13 (15 cases) follow one scenario defect plus the group deadline. R2a-5 to R2a-8 (6 cases) are the window-coverage family. R2a-9 (2 cases) and R2a-10 (1 case) are separate inspection-driving defects.

### ItemPress records (RR-06 comparison)

`input.phase06.ItemPress` was traced through every draw of each role (`.local/temp/06-25-r2a-press.cjs`), comparing `Sequence` before and after each click as RR-06 requires.

- **Conflicts Ctrl-click (guest-1, `128e5f25-…/guest-1/draws.ndjson`).** Before the click no press existed (`ItemPress` null through draw 441). At draw 442 `Sequence` went from none to 1 with `Item` 25 (the IT-01 money cell), `External` true, `Button` left, `CtrlFlag` false, `CtrlHeld` true, `DrawnToken` 3 = `ExternalToken` 3, `ExternalKind` `Stash` and `Branch` `quick`. The quick withdrawal followed and the case passed. This proves the Run 1 and Run 2 Ctrl-click cause: the native click's `InputEventMouseButton.CtrlPressed` flag is false while Ctrl is physically held, and only the held-key fallback in the RR-01 press branch selects `quick`. The record disappears while the inventory is closed (draws 548 and 895) and reappears with the same `Sequence` 1 when it reopens at draw 584. That is the RR-06 staleness, visible but harmless here because the sequence was compared. `loserPress` is null because the losing guest never pressed an item.
- **Stash Ctrl-click (solo).** Not reached: the stash case was blocked by R2a-2. The solo record shows four presses, all before the exception: three right-click menus (sequences 1–3, `Branch` `menu`) and the Shift-press on the berries (sequence 4, `ShiftFlag` true, `ShiftHeld` true, `Branch` `split`, draw 229). No later press was recorded, as expected, since the split drop goes through `PointerRelease`, not `ItemInput`.

### Image identities from run 2a

All images are decoded 1280×720 PNG files. They are diagnostic history, not acceptance evidence. The captures include the third-party performance overlay noted under Environment. Paths are relative to `.local/runs/game-tests/335e06c4-0187-48d8-8fd5-22b53a472f2a/`.

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/draw-inventory-equipped-4.png` | 78891 | `7844779a9c8d34a972502d87ffbce8ca57e57206229d4a4d2899c263f3b16d38` |
| `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/draw-inventory-nested-5.png` | 94700 | `97acd1534e94ebeb153d4441bcc65cb1594a5b4ab06430896bf30c2e62dfdb05` |
| `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/draw-inventory-split-6.png` | 107898 | `bb3c6949bf72e7de2928b1970e7832f797cf8072d34224a00c08616f067acd17` |
| `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/draw-movement-air-3.png` | 52614 | `41bcc34506eb738a013ab2c0a97abff1013b90f9adf7bcfe0d155d815d92d271` |
| `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/draw-movement-sprint-2.png` | 51964 | `265ef8de7daab48d6ffc240e5ab0be04346a5baec0c859ba101ac901e45c7df9` |
| `0cef6c79-e7d9-4538-a81c-88232e65421d/solo/draw-world-walked-1.png` | 51235 | `704980c3649c99595ef88c50319e9860a7ba6a0155243c941e0699c93b36e4ba` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-1/draw-conflict-current-guest-1-2.png` | 118357 | `9bf2e9dab4ac24044c608cf0b6932ad3bc4c666c6d557ec266c5fd46b7b6b136` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-1/draw-conflict-original-guest-1-1.png` | 116108 | `5ceec130acc6736aaf3d647bfad68bc779b17429c33b374c91c6fc7fd1dfcac3` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-1/draw-succession-current-guest-1-3.png` | 63607 | `4afc7c447e2713e3fbc49343132c6265965ecfab8f94a40c1c5867ba1894d9b3` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-2/draw-conflict-current-guest-2-3.png` | 62306 | `68fb581418bf18d7cd3da109b1492b9fa425c9051be506580f53033b3f3c9db3` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-2/draw-conflict-original-guest-2-1.png` | 115505 | `d229560a4d11b6c209abe540e79d54c62475473cf2bad0d6c10fb025a8f296f2` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-2/draw-conflict-revoked-2.png` | 62554 | `5d0184d1cae1ab75b6b7d3590c07a2f3fa703cba44703e91572f356190086050` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-2/draw-succession-current-guest-2-4.png` | 63645 | `94864d81a0cd09c7b4ee10946628cabc794a6a4ba7577b8252d9a69790a2c888` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-3/draw-conflict-current-guest-3-2.png` | 116035 | `72651bc7e79f2897bb04692fe8abce4657a1cdf0837e603fbe7289444a4ebeff` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-3/draw-conflict-original-guest-3-1.png` | 115348 | `8d3049b81700771e7137c69e737d249e0e4eaf7df909df275ca88f67453cf385` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/guest-3/draw-succession-current-guest-3-3.png` | 63823 | `f72a139ac28d144ddc2bfe61a77bf75573950eccf5587a44e459f6c46ab1bea3` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-conflict-current-host-2.png` | 71249 | `49dd0d28e1f4a4ffad9036b185221e291902d94c766c298628b0b96d66e161c4` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-conflict-original-host-1.png` | 70393 | `2c9befbb9b1144c86b9178fd25931f22c9de57006b61b1381d79dd34615c7fdb` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-chosen-6.png` | 54959 | `67597e8670bd59bd70866e16860a37da3286a27595f70b91b97d408a3d8342d8` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-current-host-9.png` | 76688 | `adb96cb2654972536fa9ac568bfc9a543bd0c47accb8849581ad6b4d91574275` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-death-3.png` | 57305 | `587c5826720bff9bb81c1a2f014abe636a353cfb86424940ca8f67dd564f86bf` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-lost-7.png` | 52579 | `8c13e0033e37404ce9b1be634865cfd2eac8fe52d803e434a971f411b79858f0` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-next-4.png` | 55903 | `8b943d17fc07fb8dc26ef3bb3405b629426a4ba826ccff7da62dd8a7e1d16cc0` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-previous-5.png` | 56105 | `3995698e3e839ac7e8a1d8ac98a44c99a172a0891878204a40d14512c33a1252` |
| `128e5f25-aefc-4d1b-bd23-32b781185954/host/draw-succession-transfer-8.png` | 76726 | `34570e773d5920a5136924ff65ac5110415581cdd13d01692b6890a9edac4cdb` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.empty-character.png` | 92654 | `0686a3238a1ca5eec3b433a6c2356d0e38c882a77ad2387b1421574c44efd0be` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.empty-recovery-reset-1.png` | 129529 | `d7edf192c76c622d9ad3622dd35bec85a0966f7f9f96fa2b9372d4bc41c38834` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.empty-unavailable-character.png` | 65074 | `f4bd12d3fcdcc51dc5b0be569490497bb4c9fd7a158e5fb45c646c3da34f1d2c` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.error-failed-character.png` | 77011 | `96979864638046743eb10f6fc9652f943d3963eb2aaff0dc5ed71c0a60c44340` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.error-recovery-reset-1.png` | 129440 | `c9545cccd21fe8ad5d843f379b80402f94745671b4c27a0210a64369382868c6` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.error-restored-character.png` | 91291 | `949e8843ce0bfd8c9347c3ba5a98ae4384e1ec4fe882e1e45a2efefafb6a0570` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.loading-character.png` | 92783 | `3044a9458ee6288abe1ae8a65546733f464ec6562b2fcd78eaeb089ce88db105` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.loading-current-character-loading.png` | 72382 | `4577f1587e2ad0f3d0b364fbe8a16bdcf00d79d07632fafe8ad70fc34367eac5` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.loading-recovery-reset-1.png` | 129620 | `152f5bd2f63a3445e6d06312f44412f8ebc81efb0ee6f196271c6d2d5424dc41` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.long-text-character.png` | 91178 | `1aff5da3667b183f00394ed45c8d579c391e3225ac0894475c94d2b057f652ee` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.long-text-long-character-provenance.png` | 109571 | `0556f82caeed40881be801cf60dd85b2042027c056da0947fb598890d6fe49f9` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.long-text-recovery-reset-1.png` | 129759 | `b950eed7f8dad6e15b2d0a1accf417e7d0c3503e558ab971376ded9573babc5b` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.overflow-character.png` | 91375 | `a41059f3a7a5c7275b610b13dfd56f7b6c90a385948a7dde3a5a7a0084d088c9` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.overflow-reach-overflowed-transport.png` | 87956 | `023ce9d31e493ae95b3df1817f20b533e5b0e4518dabf0af2243d062c8bde809` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.overflow-recovery-reset-1.png` | 129483 | `4cb8ef4760ad4180719bf13d6b63ffc24d48ac66a762b1fb8510301e89fd9723` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.partial-failed-character.png` | 76907 | `88024a1d90a85d2b1f4a0110dc29090815fe844d4610150cd18ac905ae850f5f` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.partial-recovery-reset-1.png` | 129305 | `a870976bfc9642c40f9a48c39fd5e302108394b4468544db2c2528e66c3f2b62` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.CHARACTER-PREVIEW.partial-restored-character.png` | 91096 | `7730a79ddaabcddaac0a67825825329208b5119d81a1eefc3aefeee0f3aa7e07` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.empty-recovery-reset-2.png` | 129536 | `84a739a0371d9c0721c991628c67fd0120ce2ffd2dd864e3794a5edd59a8cf16` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.error-recovery-reset-2.png` | 129550 | `8eb6c204161d02822c0d8b0ffa93583d983aa4b28a47898bee214212dde10437` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.loading-recovery-reset-2.png` | 129405 | `0c0d385b0b3b97cc10ee26b8abdbee2461c41548af65aea0e941ff013f5ea8a0` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.overflow-recovery-reset-2.png` | 129442 | `a46fcc8d1188c4d942df8a46866a23e325124dbe5d2f32826057cf9e1e710fcd` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.partial-recovery-reset-2.png` | 129541 | `20ef5587625ce1f027c19e6f42f2deabdae53039859dbe7a23074aac87c0a191` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.populated-recovery-reset-2.png` | 129528 | `5229503e523a1fcbaa7009a990dbf793e4159f3b9d7dd5f0fb94c1775083335e` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.UIH.UI-COLLECTIONS.zero-one-many-recovery-reset-2.png` | 129402 | `327c127c2bbcddaa72081b3f6a5756433f791e1469c91a21053204e693e8ecae` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H14-actual-empty-ammo.png` | 95131 | `c4ab017e577e7d49922fa0471dadaa6ee39db673129b19449b8731ee2f41ef85` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H14-bow-preview.png` | 98927 | `6004647c8f09e35303d677ff4e720d27d55c3dae5489f8692ce49af97ddbbf81` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H14-recovery-reset-2.png` | 129516 | `e8afff2ea2948548c235c712ba9c60de5a6187fd4fef5ff3e525d934847352e1` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-authored-walk.png` | 100902 | `6a55819cd952afd2b1c15c7e92f74d272d40309462570515dee37a62da875429` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-exact-second-frame.png` | 96954 | `5111d4639141a4f27b273af5c25a1b769cbf364168585242e0f30e3cd686d056` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-held-walk-endpoint.png` | 97192 | `220e1489e722d716bcd76dcae2dc516187d472ab0b6ed8640bcdde76d6a552e0` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-recovery-reset-1.png` | 129574 | `935d9fbab6aa5c344001ac975e1403284b974994fb51c5306cf6663835c9a063` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-start-jump.png` | 95681 | `ff8093b74f856995df485cefc17a31a02b557c70ab0fa1a6fd70ac9404848390` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-start-walk.png` | 96381 | `9422cf6312fbd48946c6944a5e4212750f7d1e915aaafe1bd604a0c2a5ee2402` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-step-held-jump.png` | 97471 | `5eed5d85506122b3ae17e1269732281834cbeac8d59e0d96d8cf46f3e229af7e` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-step-jump-landing.png` | 97525 | `ad22deccd0bdf5b9c791574c0c79c80e65c70717518e3919e907f7a1d2aa7638` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H16-step-nonuniform-jump.png` | 97428 | `591baeddbdc1d36a6fcb420549eb18de187a7053a9b286eccb4fb5b316b362d2` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-active-melee.png` | 97317 | `d98189a787bf060d151aecfd6f22b4298ba04a024796f655e916dcaebbbe7f7a` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-advance-transport.png` | 98554 | `a68eb6b6c10bc4847cccef4a7c754efeea407bc58dbe7a239d0e894e58196edd` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-character-preview.png` | 98037 | `4d4bb9a526d94fc94135a93009ba2dee9f8947da5b002ec0530bc9fecc6cf3fc` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-persistent-corpse.png` | 86209 | `53b0e39d4c9fd8b0abebb4ea1dd04a6370ecd3d7792cb1b8c773514e99f3f0fe` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-recovery-reset-2.png` | 129577 | `652732ec67cf2184fd1e9fc97b36948206411621062510fa60fa649c50471c2d` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-reset-transport.png` | 96695 | `294a4ba0ffa61b91b7149b321e7772dd89866b497a063ac225522243e8aa386b` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H17-walking.png` | 96014 | `6ca6f3c05068213a46f16d8cff585c008c780183c41308c12307f95c918311fc` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H18-recovery-reset-2.png` | 129427 | `b99af6dd14df2681f0e8c1a7c702832fc8914b72e2e9586baf83824fe17613f4` |
| `d4c4cd48-2b4e-4297-8c4d-f4611ef3f43a/inspection/asset-pipeline.heldout.H18-walking-melee-body.png` | 98333 | `11eab5448e9558637ddb4c06cceb930456e62f7d50a86d808f3049c716ea152f` |

The 42 inherited lan-checks captures are under `ac2ede97-e39d-4474-a815-8b77df7da101/G2/` and `G3/`, and each case's `summary.json` lists them with their hashes. The P1–P4 hub captures of `13ecb196` are in asset-pipeline run `5be894bf-264b-41c2-a2b3-9a03f693537f/hub/`. Among them, `rendered.hub-smoke-source-details.png` is 145670 bytes with SHA-256 `452be5e6d6cbc2f3c18851a95c50e7bcd6bc8d0c112414777d2170654396f8b6`, and `rendered.hub-smoke-death-step.png` is 79630 bytes with SHA-256 `4258aa2b0846e275a4cdc87c1182d40d4f6384d0501ae3ee0993cbf69a188c99`. They stay pending review.

### Run 2a outcome

Run 2a did not pass: 28 failed and 2 blocked in `335e06c4`, and the newly affected case passed in `13ecb196`. No repair is made in this record. The next repair round also owns the orchestrator-accepted RR-06 to RR-08 and the two known older failures recorded in 06-REVIEW.md ("Orchestrator acceptance (2026-11-28)"). Each repair round goes to a fresh executor and a fresh independent reviewer, and is appended here as Run 2b and so on. The fresh full selected-set run stays with 06-15.

### Repair round 3 scope decisions

These decisions were taken by the orchestrator for repair round 3 and are recorded here unchanged. They are not reopened by later repair rounds.

1. **`asset-pipeline.runner.prelaunch-source` stays expected-blocked.** Round 3a (`58d8216`) cleared its `SELECTION_IMPACT_MISMATCH`. The next control, `unrelated-passing-case`, stops at `EVIDENCE_GIT` merge-base, because `verifyFixProof` (`asset-pipeline/scenarios.cjs:274`) needs the CR-01 fix commit `ef9e58c`. That commit exists only on `feature/04-asset-production`; PR #5 was squash-merged as `1a14684`. Under Phase 5 CONTEXT D-46 the `runner.prelaunch` gate stays expected-blocked, without pass credit, until Phase 11 (TEST-12). It is not repaired in Phase 6.
2. **Eight pinned Phase 4 recipe cases are deferred.** They fail on pre-move paths, never ran earlier in this phase, and were selected only because the asset-bindings rederivation touched `pack-index.json` and `delivery.json`:
   - `asset-pipeline.audio.feasibility` and `asset-pipeline.media.conversion`: `CAPTURED_ROOT_REQUIRED`, documented in `src/godot-game/tools/README.md`;
   - `asset-pipeline.media.scale`: missing `tools/phase4/extract-media.py`;
   - `asset-pipeline.bodies.b-wide` and `asset-pipeline.bodies.complete-fit`: missing `production/phase4/bodies-b.zip`;
   - `asset-pipeline.buildings.defense-state`: missing `production/phase4/main-buildings.zip`;
   - `asset-pipeline.export.profile`: missing local checkpoint `04-02-entry-93386745`;
   - `asset-pipeline.export.layout`: `EXPORT_SOURCE_CASE` on `src/core/obj/…AssemblyAttributes.cs`.

   These failures predate Phase 6 and are not caused by it. They are deferred to the D-43/D-46 relocated-tree provenance work and must be named as open items in 06-25-SUMMARY and in 06-15.
3. **`asset-pipeline.export.profile-boundaries` is repaired in round 3b.** `export-profile.cjs:197` named `relative`, which 11a7ca3 had removed, so every native observation threw `ReferenceError: relative is not defined`. Round 3b (`a8588ef`) names the pinned console executable instead, as 11a7ca3 already did for the engine hash check. The case then passed on its own: game-tests `2a5841cd-9890-467c-ae5f-3a7ed99c442c` (asset-pipeline `a4dabad9-d75d-4df8-b61b-7aa5cf1df57d`), 1 passed of 1, on `a8588ef`.

**Cause E: resource view controls clipped by the preview (repair round 3c, creator decision "Control column").** Proven: `ResourceView.Build` (`IdentityKit.cs`) placed its `Controls` box (Identity, State, Time, Play, Step) at (8, 300) inside the clipped preview `Surface`, which measures 697×290 at 1280×720, so the controls were neither drawn nor clickable. Diagnostic runs `65c84b6a-a216-4f67-af3b-c91529aa05bd` (on `190b169`) and `b8b51394-7e03-4540-a49e-04bb02ec600e` (on `a2f800e`) report `HUB_SMOKE_CONTROL_CLIPPED …/ResourcePreview/Controls/State point=900,645 clip=…/Preview/Surface rect=559,294,697,290`. This blocked H17, the eight UI-COLLECTIONS cases and the Phase 5 H12/H13 contracts on `RESOURCE/Controls/State` and `/Controls/Step`. The creator chose the control column. `8f0b9d1` places `Controls` at (8, 8) as a fixed 264-pixel column: the Identity label wraps, State clips its text, and State and Time take the column width. The art and the UI library start at x = 280, and corpse, crowd and wildlife art keep their arrangement shifted clear of the column. `InspectionShell.Layout` now sizes `Art/LibraryScroll` to the rest of the surface instead of a fixed 700×280. Node paths are unchanged. H17 and the UI-COLLECTIONS steps check before the State choice that every control lies inside the surface, ends left of the art and clears the library (`INSPECTION_COLUMN_LAYOUT`). The checks read local positions summed from `/root` (`f068b49`, `328d28e`), because the live inspector reports no `global_position`. The diagnostic runs then exposed three further defects, repaired in `f403644`. The UI-COLLECTIONS.overflow inventory bar lay right of the library viewport: the reveal now pages a horizontal track first, and a track click reveals the bar end it clicks. In UI-COLLECTIONS.loading the menu chose a row seven taps down although all twelve taps were acknowledged: `choose` reads the selected row and walks the menu once more on a mismatch. H17 expected `eventCount` 0 after the silent restore, but `AppearanceState.Restore` keeps the one explicit death without replaying it (`AppearanceStateTests.Restore_ReplacementGear_AppliesSilentlyAndDetachesInputs`), so the check now expects 1. The rederivations are `b13013b` (current replay and spans rows) and `90ca850` (ac-08 bindings); the asset bindings did not change. The diagnostic runs, none of them phase evidence, were:

- `6790cd24-b766-4b0f-986c-f7c64541129c` (`90ca850`): H14, H18 and `rendered.hub-navigation` passed, and the column check could not read `global_position`.
- `2633a81c-49f0-4c3b-827c-74df197c93ad` (`f068b49`): the same geometry read failed.
- `905d4778-5ff6-4d21-9693-5bc5e7593853` (`328d28e`): six of nine passed, with the three defects above.
- `75735ebd-0b5c-481b-9b6e-00ce8e56ca23` and `cecbd0b2-a794-456a-bdd2-935cf8628865` (`f403644`): every case that ran completed its steps. The Claude desktop window took the foreground in the first run, and the second ran past the 17-minute group budget at UI-COLLECTIONS.overflow.
- `59cd84ee-5f1d-4a33-b8ec-927a73bdb8c3` (`f403644`): all eight UI-COLLECTIONS cases passed.
- `11ddf1d1-3fb2-4fe4-b637-58d962a19cf5` (`f403644`): H14, H17 and H18 passed.

`rendered.hub-navigation` passed in `6790cd24`. On `f403644` it was blocked three times by `OWNED_FOCUS_UNACKNOWLEDGED`: the restored Claude desktop window (`claude.exe`) held the foreground when the second process launched. H12 and H13 are planned (Phase 11) and cannot be selected; their contract steps use the same controls. Open item for 06-15: with every case progressing, the 18-case `phase06.inspection` group needs about 26 minutes (H14 217 s, H17 159 s, H18 332 s, about 57 s per UI-COLLECTIONS case and about 45 s per CHARACTER-PREVIEW case). That exceeds its 17-minute driver budget (`phase06-inspection.cjs`) and the 20-minute scenario-group limit (`game-tests/suites.cjs`). Raising both budgets or splitting the group is a runner decision that this round does not take.

**Scenario group time limits (repair round 3d).** Measured from the slowest full-step runs on `f403644` (`11ddf1d1`, `59cd84ee`, `cecbd0b2`) and, for H16 and the six CHARACTER-PREVIEW cases, `335e06c4` (on `2e7e176`, whose cases ran their steps and failed only at evidence lookup), the 18 cases need about 1632 s, or 27 minutes. The cases are H14 227 s, H16 105 s, H17 163 s, H18 335 s, the UI-COLLECTIONS cases 529 s (overflow 98 s, zero-one-many 82 s, the rest 50–60 s) and the CHARACTER-PREVIEW cases 273 s (37–56 s each). The group adds 30–240 s for launch, resets and cleanup. `bc44e03` and `d0355b9` replace the fixed limits. A scenario driver may export `budgetMs(ids)`, and the runner bounds the group subprocess by that budget plus 5 minutes. The budget is capped at 60 minutes, and an invalid or uncovered budget blocks the group before launch. A driver without a budget keeps the 20-minute default. `phase06-inspection.cjs` sums per-case allowances of about 1.4 times the measured durations, plus 60 s for the session and 10 s for each reset. All 18 cases get 2660 s (44 min 20 s) with a 49 min 20 s subprocess limit. A focused selection stays tight: H18 alone gets 540 s. Its open context lists the selected cases as `selectedCases`. Passing them as a second `open` argument in `bc44e03` set the headless driver's `rendered` flag, and game-tests `cf2ac024-207e-4e0c-bfee-3b8aba4f5cb6` failed the six `phase06.headless` cases. `d0355b9` fixed that. No other group was changed:

- `phase06.solo`, `phase06.lan` and `phase06.packaged` ran 30–80 s in recent runs, far below the 20-minute default.
- `asset-pipeline.headless`, the full 71 cases, ran 6569 s and 6590 s (`c5a10676`, `b6c49a11`) against the 150-minute adapter limit, about 1.37 times its run time.
- `gameplay-checks.headless` peaked at 1034 s against 70 minutes, `lan-checks.headless` at 415 s against 35 minutes and `verification.engine` at 931 s against 2 hours.
- `asset-pipeline.rendered` (`rendered.hub-navigation`) peaked at 141 s against the same 150-minute limit.

No binding changed: the asset-bindings, current-replay and ac-08 `--check` modes pass on `d0355b9`. The selector against `8bf1b43` adds no no-window case beyond the phase baseline. Game-tests `b859ccea-3ecd-4d9f-a1d0-df01587b7f4b` on `d0355b9` passed 10 of 10 checks: `basic.strict-build`, `basic.repository`, `basic.pure`, the six `phase06.headless` cases and `phase06.packaged`. The game-tests and phase06 driver Node tests pass 131 of 131.

## Run 2b: focused attempt after repair round 3

These focused results are diagnostic. They are not the phase's final pass, and no case below receives Phase 6 credit from them. The P1–P4 judgments, the solo and four-role image judgments and the 18 handoff judgments stay pending for 06-15. Run 1, Run 2 and Run 2a above are unchanged. The `.local/runs` artifacts are kept; 06-15 owns their cleanup after its final record.

| Field | Value |
| --- | --- |
| Invocation | `2ce08000-7afc-4a4a-9b4d-0c3d3e4e4317` |
| Newly affected invocation | `4004851c-0dfc-493d-bc23-5a8eedf443c4` |
| Tested revision | `87fa6cb4b6b77e061f244da743424fb566a1d9b4` (clean worktree, `sourceChanged` false in both reports) |
| Review record | `.local/temp/phase06-review.json`: revision `87fa6cb4b6b77e061f244da743424fb566a1d9b4`, reviewed source `1cd8c203701873421dee05e8928c018ff5243db2`, reviewer "gsd-code-reviewer (fresh and independent; repair round 3 review 37379fa and re-review 49b54c3); RR3-04 accepted by the orchestrator with a doc correction in 87fa6cb", status `clean`, reviewed range `a9ac95f..1cd8c203701873421dee05e8928c018ff5243db2`. Between the reviewed source and the tested revision, `06-REVIEW.md` (the re-review and the orchestrator acceptance) and `docs/workflow/local-testing.md` (the RR3-04 documentation correction the orchestrator accepted) changed. No source, test or tool file changed |
| Repaired range | `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d..1cd8c203701873421dee05e8928c018ff5243db2` (repair rounds 1 to 3, with the round 3 re-review fixes) |
| Commands | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/ee17949e-45ed-4486-9915-dc0b7029cdf1/summary.json --review .local/temp/phase06-review.json`, then `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.rendered.hub-navigation --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop (one 3840×2160 physical monitor); each game client measured 1280×720 physical pixels; PowerShell 7 (`pwsh`) on PATH for the run only. A read-only watcher logged every foreground change during both invocations. No user window was closed and no process was killed |
| Window minimize | Immediately before each invocation every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and checked with `IsIconic`. Before `--failed`: `2026-11-28T18:56:24.498Z claude.exe pid=32484 hwnd=58984652 IsIconic before=False after=True`, foreground then `explorer` `Shell_TrayWnd`. Before `--case`: `2026-11-28T21:50:14.015Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground `explorer` |
| Foreground during the runs | Outside owned Godot clients, the drivers' focus windows, the Windows desktop (`Progman`, `Shell_TrayWnd`) and Idle, the foreground went three times to another process, each time while only headless groups were running (`gameplay-checks.headless` ran from about 18:58 to 19:15): the Claude window from 18:59:39 to 19:01:03, the Windows Settings window (`ApplicationFrameHost`) from 19:01:10 to 19:01:18, and the Claude window again from 21:12:18 to 21:12:23. No other process took the foreground while a rendered group ran (solo 18:56:52–18:57:06, LAN 18:57:26–18:57:43, `gameplay-checks.rendered` 19:15:26–19:19:05, `lan-checks.rendered` 19:23:45–19:25:57, inspection 20:34:59–21:04:28, hub 21:51:01–21:52:49) |
| Timing | `--failed`: started `2026-11-28T18:56:25.370Z`, finished `2026-11-28T21:49:46.498Z` (10401.128 s). `--case`: started `2026-11-28T21:50:14.856Z`, finished `2026-11-28T21:52:59.768Z` (164.912 s) |
| Status | `--failed`: `fail`, 51 passed, 6 failed, 0 blocked of 57. `--case`: `needs_review`, 1 passed, 0 failed, 0 blocked of 1, with P1–P4 pending review |
| Selection | `--failed` selected all 57 run-1 failed and blocked cases (`repairOf` `ee17949e-45ed-4486-9915-dc0b7029cdf1`); the three verification groups were narrowed to their failed members. `--case` selected the newly affected case below |
| Disk | D: had 14 GB free before `--failed`, 9 GB after it and 9 GB after `--case`. `.local/temp/build-*` was deleted after each invocation |

### Newly affected selection

The selection used the read-only catalog `select()` in phase-end mode for phase 6 (`.local/temp/06-25-rr-select.cjs`), first with base `7eba9ade2305068f4fa3eb94bc9512f0b62ef4a4` (the commit that recorded Run 2a, base of the repair round 3 delta; 34 changed paths up to the tested revision), then, as a cross-check, with base `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` (115 changed paths). Both select 162 cases, 49 of them tier 3 (the only tier with `needsGameWindow`). 48 of the 49 are run-1 failed or blocked ids. Tier-3 rows whose reason is "declared input changed" or "affected by …" were kept, and the 57 run-1 ids were removed. One case remains:

- `asset-pipeline.rendered.hub-navigation`: affected by inspection, asset-rendered (it passed in run 1, Run 2 and Run 2a).

Exclusions, by name:

- **Planned cases that cannot be selected (`SELECTION_PLANNED`).** `select()` omits planned cases before the impact test. Treating them as required shows 95 planned tier-3 cases that the changes would otherwise affect: `asset-pipeline.heldout.H01` to `H13`, `H15`, `H19` to `H34`; the planned `asset-pipeline.UIH` cases of `HUB-NAV` (`loading`, `error`, `overflow`, `long-text`), `HUB-REGISTER` (8), `CHARACTER-PREVIEW.populated`, `WORLD-ITEM-PREVIEW` (6), `UI-FORMS-CONTROLS` (6), `UI-TEXT-STATUS` (8), `DATA-TEXT-INSPECTOR` (8), `AUDIO-AUDITION` (8) and `UI-FIXTURE-PREVIEW` (7); `asset-pipeline.rendered.audio-audition`, `asset-pipeline.rendered.packaged-relaunch`; and the planned acceptance procedures `A-01`, `A-05`, `A-22`, `A-23`, `A-27`, `A-38` and `A-47`. The four planned tier-2 cases `asset-pipeline.runner.prelaunch`, `runner.selection`, `acceptance.judgments` and `acceptance.artifacts` are also omitted.
- **Expected-blocked and deferred items.** `asset-pipeline.runner.prelaunch-source` (expected-blocked under D-46, scope decision 1) and the eight deferred Phase 4 recipe cases of scope decision 2 are tier 2, so they have no game window and are outside a rendered `--case` selection. None was run here.

Newly affected rendered cases: `asset-pipeline.rendered.hub-navigation`

### Groups

| Invocation | Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `2ce08000` | phase06.solo | 5 | 1 | 0 | 1 | 28.743 s |
| `2ce08000` | phase06.lan | 3 | 0 | 0 | 4 | 37.346 s |
| `2ce08000` | phase06.headless | 1 | 0 | 0 | 4 | 26.649 s |
| `2ce08000` | gameplay-checks.headless | 1 | 0 | 0 | 0 | 1020.495 s |
| `2ce08000` | gameplay-checks.rendered | 8 | 1 | 0 | 1 | 231.372 s |
| `2ce08000` | lan-checks.headless | 1 | 0 | 0 | 0 | 267.164 s |
| `2ce08000` | lan-checks.rendered | 8 | 4 | 0 | 14 | 142.453 s |
| `2ce08000` | asset-pipeline.headless | 3 | 0 | 0 | 0 | 4111.844 s |
| `2ce08000` | phase06.inspection | 18 | 0 | 0 | 1 | 1806.750 s |
| `2ce08000` | verification.rules | 1 (21 of 21 nested) | 0 | 0 | 0 | 1897.456 s |
| `2ce08000` | verification.engine | 1 (2 of 2 nested) | 0 | 0 | 0 | 783.384 s |
| `2ce08000` | verification.state | 1 (1 of 1 nested) | 0 | 0 | 0 | 26.993 s |
| `4004851c` | asset-pipeline.rendered | 1 | 0 | 0 | 1 | 145.658 s |

The 18-case `phase06.inspection` group ran 1806.750 s within its 2660 s driver budget and 49 min 20 s subprocess limit (repair round 3d). Cases run by an inherited suite still report `durationMs` 0; their time is in the group wall time.

### Case outcomes

Passed in `2ce08000` (51): `phase06.solo.world` (1.270 s), `phase06.solo.movement` (2.399 s), `phase06.solo.stash` (2.107 s), `phase06.solo.combat` (1.671 s), `phase06.solo.life` (3.154 s), `phase06.lan.population` (6.687 s), `phase06.lan.conflicts` (4.111 s), `phase06.lan.succession` (5.389 s), `phase06.headless.lan-privacy` (14.663 s), `gameplay-checks.core.permissions`, `gameplay-checks.rendered.tracer` (Critical, 5.147 s), `gameplay-checks.rendered.menu` (21.430 s), `gameplay-checks.rendered.directions` (29.954 s), `gameplay-checks.rendered.distance` (29.921 s), `gameplay-checks.rendered.world` (97.487 s), `gameplay-checks.rendered.lifecycle` (16.259 s), `gameplay-checks.rendered.quit` (7.771 s), `gameplay-checks.rendered.resources` (5.193 s), `lan-checks.core.permissions`, `lan-checks.rendered.entry`, `lan-checks.rendered.browser`, `lan-checks.rendered.join-errors`, `lan-checks.rendered.profiles`, `lan-checks.rendered.focus`, `lan-checks.rendered.admission`, `lan-checks.rendered.guest-lifecycle`, `lan-checks.rendered.host-loss`, `asset-pipeline.content.native-permissions` (3962.643 s), `asset-pipeline.export.hub-consumer` (47.045 s), `asset-pipeline.export.portability` (101.805 s), `asset-pipeline.heldout.H14` (227.601 s), `asset-pipeline.heldout.H16` (204.465 s), `asset-pipeline.heldout.H17` (162.948 s), `asset-pipeline.heldout.H18` (334.899 s), `asset-pipeline.UIH.CHARACTER-PREVIEW.empty` (53.854 s), `.loading` (43.628 s), `.error` (64.173 s), `.partial` (64.236 s), `.overflow` (44.783 s), `.long-text` (44.943 s), `asset-pipeline.UIH.UI-COLLECTIONS.empty` (52.797 s), `.loading` (58.015 s), `.error` (58.887 s), `.populated` (50.502 s), `.partial` (59.901 s), `.overflow` (98.592 s), `.zero-one-many` (82.940 s), `.long-text` (62.136 s), `verification.rules`, `verification.engine`, `verification.state`.

Compared with Run 2a, 24 more cases pass. They are the solo world, movement, stash, combat and life cases (R2a-1 to R2a-4), `phase06.lan.population` (R2a-5) and all 18 inspection cases (R2a-9 to R2a-13). `phase06.solo.inventory` now passes the split that failed in R2a-1 and fails at a later step.

Passed in `4004851c` (1): `asset-pipeline.rendered.hub-navigation`, with P1–P4 pending review.

Failed in `2ce08000`. Evidence paths are relative to `.local/runs/game-tests/2ce08000-7afc-4a4a-9b4d-0c3d3e4e4317/`. Where a cause is inferred rather than proven, the entry says so.

| # | Case | Outcome | Original message | Evidence | Observed cause |
| --- | --- | --- | --- | --- | --- |
| R2b-1 | `phase06.solo.inventory` | fail (1.038 s) | `Cannot read properties of undefined (reading 'width')` | `child-3f4d36fc-f3f1-4750-b5ef-6c9c638e930a.json`; `277330cf-da56-4be9-91b6-90be5f787871/results.json`; `…/native-input-12616.json` records 52–55; `…/solo/draws.ndjson` | Proven scenario defect. The split now commits: the draws show the two IT-08 stacks of 3 from draw 235, and the Move quantity release no longer throws (f8c09f8 holds). The next step drags the ammunition (`phase06-solo.cjs:141-151`). The press, threshold move, move and release (records 52–55) were all acknowledged. Its `held` predicate `preview(draw)?.height > preview(draw).width` (`:146`) reads `.width` of `undefined` on a draw that has no visible `PlacementPreview`: optional chaining guards only the left operand, so the predicate throws a `TypeError` out of `render.until` instead of waiting for a later draw. No draw in the group's stream contains a `PlacementPreview` control. Not proven: whether the game would have drawn the preview on a later draw. The group reset after the failure succeeded, and the four later solo cases passed |
| R2b-2 | `gameplay-checks.rendered.focus` | fail (2.911 s) | `INPUT_EXIT 1: SINK_POINT_NOT_OWNED sink=1967516 point=206,166 covering window=65870 pid=8508 process=explorer title='Program Manager' rect=0,0,1280,720 topmost=False` (`gameplay-checks/windows-input.ps1:129`) | `child-fbd5513c-4924-4b37-83b3-2c0b0817477b.json` | Proven symptom: the topmost focus sink was not foreground after `Activate`, and `WindowFromPoint` at its caption point returned the desktop `Progman` window, which is not topmost. So at that point no window, not even the sink, could be hit-tested. This refutes the Run 2a candidates (the taskbar or the AMD overlay) and any external window: the foreground log shows only the owned Godot client between 19:15:26 and 19:19:05. The reported `Progman` rectangle 0,0,1280,720 on the 3840×2160 desktop shows that this driver runs DPI-virtualized (coordinates scaled by 1/3). Not proven: either the sink form was not yet shown and hit-testable when the point was read, or the DPI-virtualized rectangle and point do not match the sink's physical caption |
| R2b-3 | `lan-checks.rendered.moving-join` | fail | `EXISTING_ACTOR_STALLED` | `a79d55a9-092f-4661-bb1d-bfbb6995f6bb/rendered.moving-join.failure.log`, `summary.json` | Proven symptom: the host actor's `PositionSubunits` did not increase across a guest's join (`lan-checks/scenarios.cjs:253`). The host's D hold goes through `synthetic` ParseInputEvent while the guest window takes the foreground for its `Browser/JoinAddress` click. Window coverage is gone (Run 2a R2a-7 failed earlier, at a click). Not proven: whether the host's movement latch is cleared when its window loses focus (the D-14 focus behavior that `rendered.focus` asserts), or whether the host actor is held for another reason |
| R2b-4 | `lan-checks.rendered.walkers` (Critical) | fail | `FOUR_WALK_SPEED` | `a79d55a9-092f-4661-bb1d-bfbb6995f6bb/rendered.walkers.failure.log`, `summary.json` | Proven symptom: over at least one second of simultaneous movement, at least one participant's `PositionSubunits` delta lay outside 2.85–3.15 subunits per elapsed millisecond (`scenarios.cjs:205-207`). The report does not record which participant or the measured values. Not diagnosed. Whether it shares a cause with R2b-3 is not proven |
| R2b-5 | `lan-checks.rendered.timing` | fail | `TIMING_OVER_LIMIT` | `a79d55a9-092f-4661-bb1d-bfbb6995f6bb/rendered.timing.failure.log`, `timing-host-guest1-start-538.json`, `timing-host-guest2-start-527.json`, `timing-host-guest3-start-530.json` | Proven symptom: for the host's physical `start` (D press), guest1's bracket was 273.488 ms (delivery to first observation 199.832 ms) against the 250 ms limit (`lan-checks/evidence.cjs:38`). For the same input, guest2 measured 120.925 ms and guest3 156.129 ms. The bracket includes polling, driver, draw, capture and scheduler delays. Not proven: why only guest1 observed the start about 155 ms later than the others |
| R2b-6 | `lan-checks.rendered.host-end` | fail | `DRIVER_ACK {"nonce":"a79d55a9-092f-4661-bb1d-bfbb6995f6bb","ok":false,"error":"DRIVER_FOCUS_POINT_NOT_OWNED target=22155120 point=202,77 covering window=16844730 pid=27604 process=Godot_v4.7.2-stable_mono_win64 owned=False title='KingdomZombies (DEBUG)' rect=14,35,1330,858 topmost=False","sequence":1,…}` | `a79d55a9-092f-4661-bb1d-bfbb6995f6bb/rendered.host-end.failure.log`; `G3/native-input-36608.json` (the driver owning pid 27604) | Proven: the covering window belongs to an additional lan-checks peer, Godot pid 27604. It first took the foreground at 19:25:26 and is one of the single-peer challenger processes started by `extra()` (`scenarios.cjs:76-83`) for the earlier G3 cases. Its window lies in slot 0 (outer rectangle 14,35–1330,858, client origin 32,120), the host's slot. By design a fifth or later live peer shares a slot (`network.cjs:52-58`, `windowSlot` returns `occupied.size % count`). The challenger stayed live, so it covered the host caption point (202, 77) when the `host-end` menu step focused the host |

Shared root causes: R2b-1 is a predicate defect in the solo scenario. R2b-6 is the documented slot sharing of extra peers, which leaves a live challenger window over the host. R2b-2 is the focus sink's hit test, now located at the desktop. R2b-3 to R2b-5 are LAN movement and timing assertions that the removal of window coverage made reachable. Their causes are not proven.

### Image identities from run 2b

All images are decoded 1280×720 PNG files. They are diagnostic history, not acceptance evidence. The `--failed` report holds 178 captures: 22 solo (`277330cf-…/solo/`), 23 phase06 LAN (`207f5c33-…/`), 88 inspection (`31099007-…/inspection/`) and 45 inherited lan-checks (`a79d55a9-…/G2/`, `G3/`). Each case's record lists them with their hashes. Paths below are relative to `.local/runs/game-tests/2ce08000-7afc-4a4a-9b4d-0c3d3e4e4317/`.

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `277330cf-da56-4be9-91b6-90be5f787871/solo/draw-inventory-nested-5.png` | 94700 | `97acd1534e94ebeb153d4441bcc65cb1594a5b4ab06430896bf30c2e62dfdb05` |
| `277330cf-da56-4be9-91b6-90be5f787871/solo/draw-inventory-split-6.png` | 107898 | `bb3c6949bf72e7de2928b1970e7832f797cf8072d34224a00c08616f067acd17` |

The P1–P4 hub captures of `4004851c` are in asset-pipeline run `da595bfe-78d7-4fc1-8972-61ba23a7da68/hub/`. Among them, `rendered.hub-smoke-source-details.png` is 145332 bytes with SHA-256 `2d4c8b8b5022318e5e28919fe058822c2e0106d71fdf5c599e0d2e25fbaa76d9`, and `rendered.hub-smoke-death-step.png` is 79510 bytes with SHA-256 `4d0ed3067a7de1477a379e7604542940b2248a806e6255730bec0737cf152351`. They stay pending review.

### Run 2b outcome

Run 2b did not pass: 6 failed and 0 blocked in `2ce08000`, and the newly affected case passed in `4004851c`. No repair is made in this record and no case was rerun. The next repair round owns R2b-1 to R2b-6. As before, each repair round goes to a fresh executor and a fresh independent reviewer and is appended here as Run 2c and so on. The fresh full selected-set run stays with 06-15.

### Repair round 4

Repair round 4 answers R2b-1 to R2b-6 on base `89f2c4ff4494e621ce85ae2c53f1b816609fc687`. Its diagnostic runs used a diagnostic review record (`.local/temp/06-25-diag-review.json`, reviewer "diagnostic only (not a review)"), so they are not phase evidence and no case receives Phase 6 credit from them. R2b-1, R2b-2, R2b-3 and R2b-6 are repaired and passed in the diagnostic run. R2b-4 needs a decision (open item 1 below). R2b-5 is a real late delivery whose cause is not proven (open item 2).

| # | Case | Cause and proof | Repair | Commit |
| --- | --- | --- | --- | --- |
| R2b-1 | `phase06.solo.inventory` | Proven scenario defect. The ammunition press at its item centre (396, 328) landed on the left edge of the pouch window's grip, `Bag_63/MoveBag` (centre 475, 320, size 158×40, so x 396–554), which is drawn above the backpack. The press started a bag move: the grip moved from x 475 to 467 with the 8-pixel threshold move (draw frames 239–240 of `277330cf-…/solo/draws.ndjson`), and no item press was recorded (the draws keep `ItemPress` sequence 4, the Shift split, until the stash case's sequence 5). The game behaved as designed, because the top window takes the press. The predicate `preview(draw)?.height > preview(draw).width` then threw on the first draw without a preview | The case closes the pouch window with its `CloseBag_<id>` button and waits until no pouch control is drawn before the drag. The preview predicates now wait on draws without a preview, and the drag reports the item press since its mark when it fails. A sweep of the scenario, game-tests, lan-checks and gameplay-checks tools found no other repeated lookup whose right operand is unguarded; a test keeps it so. In the diagnostic run the drag drew the upright and rotated previews and the case passed | `5fc5ebb` |
| R2b-2 | `gameplay-checks.rendered.focus` | Proven harness defect. `rendered.cjs` starts each driver with Node `windowsHide: true`, so Windows substitutes `SW_HIDE` for the process's first `ShowWindow` call, which was the sink's `Show()`. The sink stayed invisible, `Activate` could not make it foreground, and `WindowFromPoint` at its caption returned `Progman`. A direct reproduction with the same form, spawned by Node with `windowsHide: true` and the Claude window minimized, reported `visible=False rect=156,156,456,456 point=206,166` with `Progman 'Program Manager'` at the point, the exact failure values. Spawned without `windowsHide`, or with one `ShowWindow(handle, SW_HIDE)` before `Show()`, the sink was visible, foreground and hit at its caption. The DPI candidate is refuted: the driver is DPI-unaware (awareness 0, screen 1280×720), but `GetWindowRect` and `WindowFromPoint` are virtualized consistently, and the unaware sink was hit at its caption. The LAN driver already ran per-monitor-v2, and its awareness is unchanged here | The focus cycle creates the sink handle and calls `ShowWindow(handle, 0)` before `Show()`. `SINK_POINT_NOT_OWNED` now also reports the sink's visibility. The case passed in the diagnostic run | `febc674` |
| R2b-6 | `lan-checks.rendered.host-end` | Proven, as recorded in Run 2b: all three admission challengers took slot 0 (`occupied.size % 4` with four live participants is always 0), stayed live and covered the host | `windowSlot` returns a free slot when one exists. Otherwise the launch must name the slot it covers, or it fails with `WINDOW_SLOT_EXHAUSTED`, and no slot is covered twice (`WINDOW_SLOT_COVERED_TWICE`). The capacity, race and duplicate-identity challengers cover the host, guest1 and guest2, which admission does not drive, and they quit through their menus before the case returns. The fourth discovery host covers `browser-host2`, which is not driven after it launches. Cleanup quits the latest additional peers first. `local-testing.md` states the rule beside the RR3-03 desktop check, which still checks every used slot. In the diagnostic run the challengers opened in slots 0, 1 and 2, `browser-host4` in slot 2, and `admission`, `guest-lifecycle`, `host-end` and `browser` passed | `56b0c88` |
| R2b-3 | `lan-checks.rendered.moving-join` | Proven. Since 06-10 the game applies world movement only in the focused window: `FoundationInput.WorldAllowed` requires focus (`729d651`, factored out in `fdb11ce`), and `FoundationWorldInput.LoseFocus` clears held input. In the Run 2b host draws (`a79d55a9-…/G3/host/draws.ndjson`) the host lost focus at 3518 ms when guest1's browser was used. The synthetic D press at 3948 ms then shows `polledRight` true but `direction` 0, and the host position stays −8000 through all three joins. The case re-pressed D after the guest window had taken the foreground | Each guest first focuses its Join address control (click on Address, then Tab). The host then takes the foreground and the synthetic D hold is re-pressed; the case waits until the focused host's direction is 1. The guest joins by a targeted window-message Enter, as `rendered.admission` already does, without taking the foreground. The result records `joinDelivery` with window-message provenance and no physical-input credit, and a stall names the guest, both positions and the host's focus and direction. The case passed in the diagnostic run | `d061130` |
| R2b-4 | `lan-checks.rendered.walkers` (Critical) | Proven, same cause as R2b-3. The case needs four actors moving at once, but only the foreground window applies movement. Diagnostic run: the window-message holds reached the native handler of every peer, but only the focused guest3 had direction 1 (`BACKGROUND_MESSAGE_HOLD`: host, guest1 and guest2 focused false and direction 0). With the synthetic fallback, host, guest1 and guest2 moved 0 subunits in 1000 ms (focused false, direction 0, `polledRight` true) | Diagnostics only: `FOUR_WALK_SPEED` and `BACKGROUND_MESSAGE_HOLD` now name every peer with its focus, direction, held poll, elapsed time and displacement. Passing needs a change to the game's focus contract or to the case: open item 1 | `d061130` |
| R2b-5 | `lan-checks.rendered.timing` (Critical) | The 250 ms limit is AC-07 of `03-SPEC.md` ("visible on the observing peers within 250 ms"), kept by `03-SCENARIOS.md` and `lan-checks/evidence.cjs:38`. Proven to be a real late delivery at one observer, not a measurement artifact: every peer kept drawing about every 16.7 ms, but one unfocused observer received host snapshot revisions in bursts while the others received every revision. In Run 2b, guest1 held revision 125 for 14 frames (233 ms) and then jumped to 139, against guest2's 130 → 132 → 135 for the same input; over the group guest1 had 86 revision gaps over 60 ms (up to 533 ms, with jumps of up to 33 revisions), guest2 3. In the diagnostic run the observer was guest3 instead: 27 gaps over 60 ms, and for guest1's reversal guest3 held revision 197 from 11348 ms to 11849 ms and then jumped to 229 (`observerArrival` `[[578,11348,197],[608,11849,229]]`, bracket 565 ms). The other 17 rows of the run measured 115–221 ms. Not proven: whether the host queued that peer's state (for example the `PublicParts` split path in `FoundationCoordinator.SendRunState`, which sends four parts per broadcast and no fresh state until they drain) or whether the reliable ENet channel to that peer stalled | Diagnostics only: every timing row now records `observerArrival`, the observer's revision changes from its baseline draw to its witnessed draw, and an over-limit row names them. The limit is unchanged. The next diagnostic that separates the two candidates needs game code (open item 2) | `d061130` |

`a417d73` adds the tests for these repairs: the slot rules, the admission covers and retirement, the cleanup order, the focused moving host, the walker and timing diagnostics, the sink's first hide and the solo pouch step.

No binding changed. On `a417d73` the asset-bindings (`modules=423 valid=180`), current-replay (`57 historical, 23 changed, 22 added`) and ac-08 (`rows=612 checked=301`) `--check` modes pass. `FoundationRoot.cs` did not change.

Diagnostic runs, none of them phase evidence:

- Game-tests `ef271886-0e77-4a53-a406-3b21b77a1ecd` on `a417d73`, Windows 1280×720, every `claude.exe` window minimized and checked with `IsIconic` immediately before (`2026-11-28T22:23:47.690Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`). It ran from 22:23:56.639Z to 22:26:21.293Z and reported 7 passed and 2 failed of 9: `phase06.solo.inventory` (2.219 s; solo run `7cdb3782-aa61-47af-a345-7eb00196a4d2`), `gameplay-checks.rendered.focus` (gameplay-checks `b3aa05e9-2760-405c-9f2b-41995b3d0667`), and `lan-checks.rendered.browser`, `moving-join`, `admission`, `guest-lifecycle` and `host-end` passed (lan-checks `c8d82e23-60c4-446b-874e-c705bf4aa576`, 85.147 s). `walkers` failed with `FOUR_WALK_SPEED` and `timing` with `TIMING_OVER_LIMIT guest1/guest3/reversal`, as described above.
- Game-tests `d3c4645a-1013-4fb4-b0b7-1212f11e4e3a` on `a417d73`, no game window: `basic.strict-build`, `basic.pure` and the 27 no-window cases the selector names for this round against base `89f2c4f` (the seven `gameplay-checks` core and runner cases and the twenty `lan-checks` core, network, adapter and runner cases, all affected through the solo and LAN proof inputs) passed 29 of 29 from 22:27:36.539Z to 22:52:04.121Z with `sourceChanged` false (lan-checks `25758ee7-b294-4597-acd9-e5c3b072e900`). The selector named no `prelaunch-source` or deferred Phase 4 recipe case.
- Two scratch PowerShell probes outside the repository reproduced the sink failure and its repair (R2b-2). They opened only a small owned form.

Node tests: `phase06-drivers.test.cjs` 111 of 111, and `game-tests/runner.test.cjs` with `lan-checks/*.test.cjs` 33 of 33.

**Open items for the orchestrator.**

1. **R2b-4 needs a decision; it is not repaired.** The Phase 3 case `rendered.walkers` (Critical, AC-06, AC-09, AC-10) requires four actors to walk at once on one desktop, through background window-message holds or the synthetic fallback. Phase 6 06-10 made world movement focus-gated ("panel/focus changes clear held input safely", `FoundationInput.WorldAllowed`), and only one window can hold the foreground. Changing either the game's focus contract or the saved Phase 3 case is outside this round. Candidate directions: let only the nonce-scoped synthetic diagnostic driver bypass the focus gate in observation runs; redefine the rendered case so each peer walks in turn while the other three observe, leaving simultaneous authority to `network.four-peer`; or run the four peers on separate desktops or machines.
2. **R2b-5 cause unproven.** The late arrival is real and the 250 ms limit stays. The tool diagnostics now show which observer received which revisions when. Separating a host-side queue from a transport stall needs read-only observation in game code: per guest, the host's `PublicParts` depth and split count and the encoded state size, and the ENet peer's round-trip time, variance, packet loss and throttle. That changes the foundation C# files and, through the selector, many no-window and rendered cases, so it is left for a decision.

### Repair round 5

Repair round 5 applies two creator decisions, given in chat on 2026-11-28 and recorded as [06-CONTEXT D-49](06-CONTEXT.md). They close the two open items of repair round 4 and are not reopened by later rounds. The base is `c0e796b7402e96076ea6195d413a6ca00b549700`. The diagnostic runs below used a diagnostic review record (`.local/temp/06-25-diag-review.json`, reviewer "diagnostic only (not a review)"), so they are not phase evidence and no case receives Phase 6 credit from them.

1. **Walkers walk in turns (R2b-4).** `lan-checks.rendered.walkers` walks the peers one at a time. The focused walker holds D by physical input for at least one second of its own movement at 2.85–3.15 subunits per millisecond, while every other actor stays still. The host then accepts its stop, and every peer shows it at the host's stopped position, visible and inside its camera. The Phase 6 focus gate (`FoundationInput.WorldAllowed`) and the game behavior contract are unchanged. The result records `simultaneousPhysicalInputCredit: false`.
2. **Rendered LAN on this PC uses a host and one guest (R2b-5 deferred).** Every rendered on-screen LAN case runs a host and one guest. Every four-player rendered test moves to Phase 11, including `timing`. The R2b-5 failure is deferred, not fixed: one unfocused observer received host snapshots in bursts up to about 565 ms late, against the unchanged 250 ms limit of 03-SPEC AC-07. Its cause stays unproven (the host's `PublicParts` split path or a stalled reliable ENet channel). Phase 11 owns the per-peer delivery diagnostics and the four-player timing proof ([ROADMAP](../../ROADMAP.md) Phase 11 criterion 9).

Case inventory. A reduced case keeps its ID and still checks what its name says with a host and one guest. Its four-player form is the same steps with four roles, kept as a planned Phase 11 variant `<id>.four-player` that the selector never picks before Phase 11 (`SELECTION_PLANNED`). Headless (no-window) LAN cases keep their four peers. No `gameplay-checks` rendered case launches more than one process.

**Correction (2026-11-29, fixes RR4-01 and RR4-03 of the rounds 4–5 review).** "The same steps with four roles" was not true when written. The eight lan-checks variants shared their base IDs, so the runner would have run the two-role steps for them. Each now runs under its own `<id>.four-player` ID with its own roles, hosts, images and screens. `phase06.lan.succession` also no longer shares all its steps with its four-player form. With one teammate, the host clicks Previous and the list only after that teammate has left and rejoined unfollowed, so each click must change what the host follows.

| Case | Old peers | New peers | Phase 11 case | Note |
| --- | --- | --- | --- | --- |
| `lan-checks.rendered.entry`, `join-errors`, `profiles` | discovery host + browser (profiles: + restart) | unchanged | none | Already two processes |
| `lan-checks.rendered.browser` | discovery host + browser + 3 equally named hosts | discovery host + browser | `lan-checks.rendered.browser.four-player` | Two players check discovery, the Unicode long name of the one discovered session, selection, join and manual join. Same-label identity and scroll overflow need four hosts |
| `lan-checks.rendered.moving-join` | host + 3 guests | host + guest1 | `….moving-join.four-player` | One moving-host join |
| `lan-checks.rendered.walkers` (Critical) | host + 3 guests, simultaneous | host + guest1, in turns | `….walkers.four-player` (in turns) | D-49 part 1 |
| `lan-checks.rendered.timing` | host + 3 guests (48 rows) | host + guest1 (8 rows) | `….timing.four-player` | The 250 ms limit is unchanged |
| `lan-checks.rendered.focus` | host + 3 guests | host + guest1 | `….focus.four-player` | |
| `lan-checks.rendered.admission` | host + 3 guests + 3 challengers | Phase 11 only | `lan-checks.rendered.admission` (planned, unchanged code) | Exact capacity, the final-slot race and duplicate identity need four participants and challengers |
| `lan-checks.rendered.guest-lifecycle` | host + 3 guests, guest2 lost | host + guest1, guest1 leaves and is then lost | `….guest-lifecycle.four-player` | |
| `lan-checks.rendered.host-end` | host + 3 guests | host + guest1 | `….host-end.four-player` | |
| `lan-checks.rendered.host-loss` | host + 3 guests | host + guest1 | `….host-loss.four-player` | |
| `phase06.lan.population` | host + 3 guests | host + guest-1 | `phase06.lan.population.four-player` | Two bindings and crowns |
| `phase06.lan.conflicts` | host + 3 guests; two guests contest | host + guest-1; the host withdraws first, the guest loses | `phase06.lan.conflicts.four-player` | |
| `phase06.lan.succession` | host + 3 guests | host + guest-1 | `phase06.lan.succession.four-player` | The host follows its only teammate; the lost-target hold is judged over at least 30 committed draws without another teammate |

Repairs and records:

| Commit | Change |
| --- | --- |
| `6b9b8c3` | The LAN manifest, the catalog derivation and the `phase06.lan` rows and driver run a host and one guest; walkers walk in turns; `rendered.admission` is planned for Phase 11; each reduced case gets its planned `.four-player` variant. The LAN runner launches each case's own roles and quits one process set before it launches a set with other roles. `--failed` leaves a case that a later decision made planned to its owning phase |
| `21eb98a` | Tests for the two-role rows, the planned variants, the repair filter, the role batches, the two-role roster, spread and hold, and walkers in turns |
| `7697876` | D-49 in 06-CONTEXT, ROADMAP Phase 11 criterion 9, the STATE decision, the REQUIREMENTS verification note, `local-testing.md`, `lan-foundation-checks.md` and the Phase 3 and Phase 6 saved scenarios |
| `fa48ddf` | Found by diagnostic `eff28219`: terminal validation accepted only `guest2` as the deliberately lost guest of `rendered.guest-lifecycle`. With a host and one guest the lost guest is `guest1`, so the G3 cleanup invalidated every G3 and G4 case (`TERMINAL_EXPECTED_LOSS`), although each case's own steps had passed. Validation now accepts `guest1` or `guest2`, and a test keeps host, `guest3` and a guest host loss refused |

No binding changed. On `fa48ddf` the asset-bindings (`modules=423 valid=180`), current-replay (`57 historical, 23 changed, 22 added`) and ac-08 (`rows=612 checked=301`) `--check` modes pass.

Diagnostic runs, none of them phase evidence, on Windows at 1280×720. Immediately before each rendered invocation every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and checked with `IsIconic`, and the foreground was `explorer`:

- Game-tests `eff28219-2466-4f4d-8fd7-40422ff1c2e3` on `7697876`, from 23:31:52Z to 23:34:27Z (`2026-11-28T23:31:52.578Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`): 7 passed and 7 failed of 14. `phase06.lan.population`, `conflicts` and `succession` and the four G2 cases passed. The seven G3 and G4 cases failed only with `TERMINAL_EXPECTED_LOSS` from the G3 cleanup, repaired in `fa48ddf` (lan-checks `010dd5c7-4b14-4186-b097-cb8cf7b3d7fa`).
- Game-tests `b4063a15-b325-49ec-ab9e-df4c1a91a08c` on `fa48ddf`, from 23:36:15Z to 23:38:45Z (`2026-11-28T23:36:14.691Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`), `sourceChanged` false: 14 passed of 14. `phase06.lan` passed 3 of 3 with 2 launches in 27.060 s (population 2.270 s, conflicts 2.572 s, succession 4.265 s). `lan-checks.rendered` passed 11 of 11 with 6 launches in 102.644 s (lan-checks `a6f3fbcf-be53-4741-83d9-1fa2a92a1903`): G2 discovery host, browser and browser restart; G3 host, guest1 and the replacement guest1; G4 reused the live G3 set. Walkers: the host walked 3000 subunits in 1000 ms and both peers then showed it at −3659; guest1 walked 3000 in 1000 ms and both showed it at −4850. Timing: 8 rows, brackets 116.9–148.3 ms against the 250 ms limit.
- Game-tests `1b6c6998-17d7-442d-a029-fa817c4527e0` on `7697876` and `6f89c419-7817-4ca6-a27f-ec759daf12ae` on `fa48ddf`, no game window, `sourceChanged` false: 29 of 29 passed each time (`6f89c419` from 23:39:13Z to 23:47:37Z; lan-checks `7d41a0d4-ec67-4433-833f-f07a8623a1e2`). They ran `basic.strict-build`, `basic.pure`, `basic.repository`, the six `phase06.headless` cases (their driver's `privacy` check now counts its own roles) and the twenty `lan-checks` core, network, adapter and runner cases that the selector names against base `c0e796b`. The selector named no `prelaunch-source` or deferred Phase 4 recipe case.

Node tests: `phase06-drivers.test.cjs`, `game-tests/*.test.cjs` and `lan-checks/*.test.cjs` pass 174 of 174.

**Open item for the orchestrator.** `lan-checks.rendered.admission` is one of the 57 run-1 failed ids and is now planned for Phase 11. `--failed` against run `ee17949e` omits it as planned, so a complete focused attempt can now contain 56 of the 57 ids. The automated verify and the first acceptance criterion of 06-25 Task 2 still require all 57. They need the orchestrator to exclude planned cases under D-49 before the next complete focused attempt.

## Run 2c: focused attempt after repair rounds 4–5

These focused results are diagnostic. They are not the phase's final pass, and no case below receives Phase 6 credit from them. The P1–P4 judgments, the solo and four-role image judgments and the 18 handoff judgments stay pending for 06-15. Run 1, Run 2, Run 2a and Run 2b above are unchanged. The `.local/runs` artifacts are kept; 06-15 owns their cleanup after its final record.

| Field | Value |
| --- | --- |
| Invocation | `dfc8ed01-e70b-4d8f-8d69-9531107d41c6` |
| Newly affected invocation | `a4e5650e-1d67-43f8-810c-a0f66d96ae8d` |
| Tested revision | `27d46e9c46c93171a69ba7f01e4f6139206fb5a3` (clean worktree, `sourceChanged` false in both reports) |
| Review record | `.local/temp/phase06-review.json`: revision `27d46e9c46c93171a69ba7f01e4f6139206fb5a3`, reviewed source `74c1a3f53e24d198c79e7068dde8b507380d9e4e`, reviewer "gsd-code-reviewer (fresh and independent; repair rounds 4-5 review 508f0aa and re-review 5f4b18f); RR4-05 resolved by the orchestrator in 74c1a3f (comment and doc only)", status `clean`, reviewed range `a9ac95f..74c1a3f53e24d198c79e7068dde8b507380d9e4e`. Between the reviewed source and the tested revision only `06-REVIEW.md` changed (`git diff --name-only 74c1a3f..27d46e9`) |
| Repaired range | `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d..74c1a3f53e24d198c79e7068dde8b507380d9e4e` (repair rounds 1 to 5, with their re-review fixes) |
| Commands | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/ee17949e-45ed-4486-9915-dc0b7029cdf1/summary.json --review .local/temp/phase06-review.json`, then `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.rendered.hub-navigation --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop (one 3840×2160 physical monitor); each game client measured 1280×720 physical pixels; PowerShell 7 (`pwsh`) on PATH for the run only. A read-only watcher logged every foreground change during both invocations. No user window was closed and no process was killed |
| Window minimize | Immediately before each invocation every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and checked with `IsIconic`. Before `--failed`: `2026-11-29T00:45:42.698Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground then `explorer` `Progman`. Before `--case`: `2026-11-29T03:38:45.175Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground `explorer` `Progman` |
| Foreground during the runs | Only owned Godot clients, the drivers' owned focus windows ("Owned LAN focus observation", "Owned foundation focus check"), the Windows desktop (`Progman`) and Idle held the foreground. No other process took it at any time, including while the rendered groups ran (solo 00:46:11–00:46:25, phase06 LAN 00:46:42–00:46:53, `gameplay-checks.rendered` 01:04:37–01:08:21, `lan-checks.rendered` 01:13:03–01:14:35, inspection 02:23:36–02:53:04, hub 03:39:32–03:41:19) |
| Timing | `--failed`: started `2026-11-29T00:45:43.400Z`, finished `2026-11-29T03:38:17.022Z` (10353.622 s). `--case`: started `2026-11-29T03:38:45.885Z`, finished `2026-11-29T03:41:29.559Z` (163.674 s) |
| Status | `--failed`: `fail`, 55 passed, 1 failed, 0 blocked of 56. `--case`: `needs_review`, 1 passed, 0 failed, 0 blocked of 1, with P1–P4 pending review |
| Selection | `--failed` selected 56 required checks (`repairOf` `ee17949e-45ed-4486-9915-dc0b7029cdf1`): every run-1 failed or blocked id except `lan-checks.rendered.admission`, which the catalog marks planned for Phase 11 under D-49 (06-25 amendment of 2026-11-29). The three verification groups were narrowed to their failed members. `--case` selected the newly affected case below |
| Disk | D: had 21 GB free before `--failed`, 8.2 GB after it, 17 GB after `.local/temp/build-*` was deleted, and 17 GB after `--case`. `.local/temp/build-*` was deleted after each invocation. No `.local/runs` report was pruned |

### Newly affected selection

The selection used the read-only catalog `select()` in phase-end mode for phase 6 (`.local/temp/06-25-rr-select.cjs`), first with base `7eba9ade2305068f4fa3eb94bc9512f0b62ef4a4` (55 changed paths up to the tested revision), then, as a cross-check, with base `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` (131 changed paths). Both select 161 cases, 48 of them tier 3. 47 of the 48 are run-1 failed or blocked ids. Tier-3 rows whose reason is "declared input changed" or "affected by …" were kept, and the 57 run-1 ids were removed. One case remains:

- `asset-pipeline.rendered.hub-navigation`: affected by inspection, asset-rendered.

Every rendered case changed by repair rounds 4 and 5 is a run-1 failed id and so is already in the `--failed` set: the reduced `lan-checks.rendered` cases (`browser`, `moving-join`, `walkers`, `timing`, `focus`, `guest-lifecycle`, `host-end`, `host-loss`), `phase06.lan.population`, `conflicts` and `succession`, `phase06.solo.inventory` and `gameplay-checks.rendered.focus`.

Exclusions, by name:

- **Planned under D-49.** `lan-checks.rendered.admission` (run-1 failed id, planned for Phase 11) and the eleven planned `.four-player` variants: `phase06.lan.population.four-player`, `phase06.lan.conflicts.four-player`, `phase06.lan.succession.four-player` and `lan-checks.rendered.browser.four-player`, `moving-join.four-player`, `walkers.four-player`, `timing.four-player`, `focus.four-player`, `guest-lifecycle.four-player`, `host-end.four-player`, `host-loss.four-player`.
- **Other planned cases that cannot be selected (`SELECTION_PLANNED`).** Treating planned cases as required shows 107 planned tier-3 cases that the changes would otherwise affect: the twelve D-49 cases above and the same 95 as in Run 2b, namely `asset-pipeline.heldout.H01` to `H13`, `H15`, `H19` to `H34`; the planned `asset-pipeline.UIH` cases of `HUB-NAV` (`loading`, `error`, `overflow`, `long-text`), `HUB-REGISTER` (8), `CHARACTER-PREVIEW.populated`, `WORLD-ITEM-PREVIEW` (6), `UI-FORMS-CONTROLS` (6), `UI-TEXT-STATUS` (8), `DATA-TEXT-INSPECTOR` (8), `AUDIO-AUDITION` (8) and `UI-FIXTURE-PREVIEW` (7); `asset-pipeline.rendered.audio-audition`, `asset-pipeline.rendered.packaged-relaunch`; and the planned acceptance procedures `A-01`, `A-05`, `A-22`, `A-23`, `A-27`, `A-38` and `A-47`. The four planned tier-2 cases `asset-pipeline.runner.prelaunch`, `runner.selection`, `acceptance.judgments` and `acceptance.artifacts` are also omitted.
- **Expected-blocked and deferred items.** `asset-pipeline.runner.prelaunch-source` (expected-blocked under D-46, scope decision 1) and the eight deferred Phase 4 recipe cases of scope decision 2 are tier 2, so they have no game window and are outside a rendered `--case` selection. None was run here.

Newly affected rendered cases: `asset-pipeline.rendered.hub-navigation`

### Groups

| Invocation | Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `dfc8ed01` | phase06.solo | 6 | 0 | 0 | 1 | 28.620 s |
| `dfc8ed01` | phase06.lan | 3 | 0 | 0 | 2 | 27.717 s |
| `dfc8ed01` | phase06.headless | 1 | 0 | 0 | 4 | 23.456 s |
| `dfc8ed01` | gameplay-checks.headless | 1 | 0 | 0 | 0 | 1025.598 s |
| `dfc8ed01` | gameplay-checks.rendered | 9 | 0 | 0 | 1 | 236.602 s |
| `dfc8ed01` | lan-checks.headless | 1 | 0 | 0 | 0 | 268.782 s |
| `dfc8ed01` | lan-checks.rendered | 10 | 1 | 0 | 6 | 100.855 s |
| `dfc8ed01` | asset-pipeline.headless | 3 | 0 | 0 | 0 | 4112.339 s |
| `dfc8ed01` | phase06.inspection | 18 | 0 | 0 | 1 | 1805.814 s |
| `dfc8ed01` | verification.rules | 1 (21 of 21 nested) | 0 | 0 | 0 | 1893.606 s |
| `dfc8ed01` | verification.engine | 1 (2 of 2 nested) | 0 | 0 | 0 | 781.427 s |
| `dfc8ed01` | verification.state | 1 (1 of 1 nested) | 0 | 0 | 0 | 27.007 s |
| `a4e5650e` | asset-pipeline.rendered | 1 | 0 | 0 | 1 | 144.405 s |

The 18-case `phase06.inspection` group ran 1805.814 s within its 2660 s driver budget. Cases run by an inherited suite still report `durationMs` 0; their time is in the group wall time.

### Case outcomes

Passed in `dfc8ed01` (55): `phase06.solo.world` (1.140 s), `phase06.solo.movement` (2.476 s), `phase06.solo.inventory` (1.426 s), `phase06.solo.stash` (2.061 s), `phase06.solo.combat` (1.654 s), `phase06.solo.life` (3.167 s), `phase06.lan.population` (2.463 s), `phase06.lan.conflicts` (2.638 s), `phase06.lan.succession` (4.808 s), `phase06.headless.lan-privacy` (11.568 s), `gameplay-checks.core.permissions`, `gameplay-checks.rendered.tracer` (Critical, 5.168 s), `gameplay-checks.rendered.menu` (21.446 s), `gameplay-checks.rendered.directions` (29.864 s), `gameplay-checks.rendered.distance` (29.744 s), `gameplay-checks.rendered.world` (96.492 s), `gameplay-checks.rendered.lifecycle` (16.196 s), `gameplay-checks.rendered.focus` (10.545 s), `gameplay-checks.rendered.quit` (7.867 s), `gameplay-checks.rendered.resources` (5.194 s), `lan-checks.core.permissions`, `lan-checks.rendered.entry`, `lan-checks.rendered.browser`, `lan-checks.rendered.join-errors`, `lan-checks.rendered.profiles`, `lan-checks.rendered.moving-join`, `lan-checks.rendered.walkers` (Critical), `lan-checks.rendered.focus`, `lan-checks.rendered.guest-lifecycle`, `lan-checks.rendered.host-end`, `lan-checks.rendered.host-loss`, `asset-pipeline.content.native-permissions` (3963.978 s), `asset-pipeline.export.hub-consumer` (46.819 s), `asset-pipeline.export.portability` (101.203 s), `asset-pipeline.heldout.H14` (227.569 s), `asset-pipeline.heldout.H16` (204.318 s), `asset-pipeline.heldout.H17` (162.993 s), `asset-pipeline.heldout.H18` (335.005 s), `asset-pipeline.UIH.CHARACTER-PREVIEW.empty` (53.955 s), `.loading` (43.600 s), `.error` (64.204 s), `.partial` (64.311 s), `.overflow` (44.797 s), `.long-text` (44.828 s), `asset-pipeline.UIH.UI-COLLECTIONS.empty` (52.788 s), `.loading` (58.023 s), `.error` (58.863 s), `.populated` (50.281 s), `.partial` (59.857 s), `.overflow` (98.534 s), `.zero-one-many` (82.812 s), `.long-text` (62.104 s), `verification.rules`, `verification.engine`, `verification.state`.

Compared with Run 2b, R2b-1 (`phase06.solo.inventory`), R2b-2 (`gameplay-checks.rendered.focus`), R2b-3 (`moving-join`), R2b-4 (`walkers`, now in turns with a host and one guest) and R2b-6 (`host-end`) pass. R2b-5 (`timing`) still fails. `lan-checks.rendered.admission` was not run (planned under D-49).

Passed in `a4e5650e` (1): `asset-pipeline.rendered.hub-navigation`, with P1–P4 pending review.

Failed in `dfc8ed01`. Evidence paths are relative to `.local/runs/game-tests/dfc8ed01-e70b-4d8f-8d69-9531107d41c6/`. Where a cause is inferred rather than proven, the entry says so.

| # | Case | Outcome | Original message | Evidence | Observed cause |
| --- | --- | --- | --- | --- | --- |
| R2c-1 | `lan-checks.rendered.timing` (Critical) | fail | `TIMING_OVER_LIMIT host/guest1/focus-stop arrival=[[403,8278,85],[404,8294,94],[436,8828,126]]` (`lan-checks/evidence.cjs:38`) | `ac28b7ff-1907-4c6d-b484-46a09d5a0edf/rendered.timing.failure.log`, `summary.json`, `timing-host-guest1-focus-stop-438.json`; the passing rows `timing-host-guest1-start-356.json`, `-reversal-371.json`, `-stop-385.json`; `G3/host/draws.ndjson`, `G3/guest1/draws.ndjson` | Proven symptom, the same burst delivery as R2b-5, now with a host and one guest. For the host's `focus-stop` (the owned focus sink takes the foreground), guest1's bracket was 645.295 ms against the 250 ms limit. The host's three earlier rows passed: `start` 132.467 ms, `reversal` 181.544 ms and `stop` 131.984 ms. Guest1's own four rows never ran, because the case stops at the first over-limit row. The host advanced its snapshot by one revision every draw (host draws 380–430: revisions 80–130 at about 16.7 ms each; one revision gap over 60 ms in the whole host stream, at session start). Guest1 also drew every 16.7 ms (frames 393–438), but held revision 94 from 8294 ms to 8828 ms, 32 frames, and then jumped to 126. Using the offset of its earlier on-time revisions, 126 arrived within about one frame of the host producing it, so revisions 95–125 arrived together with it. Guest1 had 14 revision gaps over 60 ms in G3, growing towards the failure: 76→85 (138 ms), 85→94 (150 ms), 94→126 (534 ms), and after it 126→158 (534 ms) and 158→207 (800 ms). Guest1's gap began at host revision 94 (host draw 394), three draws before the host lost focus (draw 397, `focusLosses` 3→4), so the host's focus loss did not start it. Not proven, as in R2b-5 and D-49: whether the host queued this peer's state (the `PublicParts` split path in `FoundationCoordinator.SendRunState`) or the reliable ENet channel to the peer stalled. The diagnostic run `b4063a15` on `fa48ddf` passed the same eight-row case (116.9–148.3 ms), so the late delivery is intermittent |

Shared root cause: R2c-1 is the unresolved burst-delivery defect of R2b-5. D-49 moved the four-player timing proof and the per-peer delivery diagnostics to Phase 11, but kept the two-player `rendered.timing` case and its unchanged 250 ms limit (03-SPEC AC-07) in Phase 6. That case can therefore still fail on this cause until it is diagnosed.

### Image identities from run 2c

All images are decoded 1280×720 PNG files. They are diagnostic history, not acceptance evidence. The `--failed` report holds 162 captures: 23 solo (`731d02ec-…/solo/`), 15 phase06 LAN (`6aec4847-…/host/`, `guest-1/`), 88 inspection (`5c494a94-…/inspection/`) and 36 inherited lan-checks (`ac28b7ff-…/G2/` 19, `G3/` 17). Each case's record lists them with their hashes. Paths below are relative to `.local/runs/game-tests/dfc8ed01-e70b-4d8f-8d69-9531107d41c6/`.

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `ac28b7ff-1907-4c6d-b484-46a09d5a0edf/G3/guest1/draw-timing-host-start-3.png` | 51761 | `ba941847ab32fd6bb0654336378a0afee3115619adfa1668a7d22dead9560027` |
| `ac28b7ff-1907-4c6d-b484-46a09d5a0edf/G3/guest1/draw-timing-host-reversal-4.png` | 53951 | `8f0fe7a8ebbaced64dfd67b9c2c2d0ff348c225ad12c326ca1f1c521ce15d200` |
| `ac28b7ff-1907-4c6d-b484-46a09d5a0edf/G3/guest1/draw-timing-host-stop-5.png` | 53281 | `22f688b6d42d03fee1848bcf41393e69f291fbfe4aa4de7bd56155f6930a1f7b` |
| `ac28b7ff-1907-4c6d-b484-46a09d5a0edf/G3/guest1/draw-timing-host-focus-stop-6.png` | 53570 | `abcd66eb39646038d55c9c8c8e0722a39b23917bc86db0dcc00dfd4811bdadcc` |

The P1–P4 hub captures of `a4e5650e` are in asset-pipeline run `e77fe65c-a12e-4982-aa41-8aaf2f863abb/hub/`. Among them, `rendered.hub-smoke-source-details.png` is 145518 bytes with SHA-256 `e7ee00297dc9df0228b546f5c9c05703d73545852518a4d71e724007c6fa8ea7`, and `rendered.hub-smoke-death-step.png` is 79833 bytes with SHA-256 `b06996c16bde2fbd27ce49b8fb557f76ffa61dba05896d31cde77e4cc9dafdae`. They stay pending review.

### Run 2c outcome

Run 2c did not pass: 1 failed and 0 blocked in `dfc8ed01`, and the newly affected case passed in `a4e5650e`. No repair is made in this record and no case was rerun. R2c-1 needs an orchestrator decision: the two-player `rendered.timing` case stays in Phase 6 under D-49, but its failure cause is the burst delivery that D-49 left unproven and assigned to Phase 11's per-peer diagnostics. The fresh full selected-set run stays with 06-15.

### Repair round 6

Repair round 6 answers R2c-1 by applying a creator decision, not by a repair. The base is `a4e43499d065f3519f90abfbe09dd9ee1e2c8a3f`. On 2026-11-28 the creator decided that the burst delivery is recorded for a later phase, not fixed in Phase 6 ("Record it for the Phase 11 or 12 or 13"), and Phase 11 was chosen. Run 2c then showed the same intermittent burst delivery with only a host and one guest (R2c-1: 645.3 ms bracket against the 250 ms limit, guest1 holding revision 94 for 534 ms), while diagnostic run `b4063a15` passed the same case. Applying D-49 consistently, the two-player `lan-checks.rendered.timing` case is now planned for Phase 11 with its four-player form. This is recorded as a dated addendum of 2026-11-29 to [06-CONTEXT D-49](06-CONTEXT.md), not as a new decision. The 250 ms limit of 03-SPEC AC-07 and the case code are unchanged. Phase 11 owns the per-peer delivery diagnostics (the host's queued state depth and encoded state size for each guest, and each peer's ENet round-trip time, loss and throttle), the root cause and both timing proofs ([ROADMAP](../../ROADMAP.md) Phase 11 criterion 9).

| Commit | Change |
| --- | --- |
| `f68effe` | `lan-checks/required-cases.json`: `rendered.timing` gets `deferredTo: 11` and a `deferredReason` citing D-49 and Run 2c, the fields `rendered.admission` uses. The shared catalog therefore derives `lan-checks.rendered.timing` as status `planned`, owner 11, no acceptance phase, with that reason as its rationale. The derivation now keeps a deferred reduced case (one with a `phase11Variant`) in its two-player group, so the row stays in `lan-checks.G3` with the play-group process reason, and `lan-checks.rendered.timing.four-player` stays in `lan-checks.G3.four-player`. Without this the base would have moved into the four-player group with the challenger reason, and its variant into a `lan-checks.G3.four-player.four-player` group. Tests: 10 required lan-checks rendered rows; the planned two-player timing row (owner 11, D-49 and Run 2c rationale, two roles, not in `--full`, `SELECTION_PLANNED` for `--case`); `--all` and `--group rendered` defer `rendered.timing` and `rendered.admission`; `--failed` leaves both to Phase 11 |
| `2b7809e` | The D-49 addendum in 06-CONTEXT, ROADMAP Phase 11 criterion 9 (two-player and four-player timing, the unproven cause, Run 2b `2ce08000`, diagnostic `ef271886`, Run 2c `dfc8ed01` and diagnostic `b4063a15`), the REQUIREMENTS amended note, `local-testing.md`, `lan-foundation-checks.md` (`--all` and `--group` print both `deferredTo` rows as deferred), the 03-SCENARIOS amendment and the STATE decision. 06-SCENARIOS lists only the `phase06.lan` cases and the `lan-checks/check.cjs` comment names `deferredTo` rows generically, so neither changed |

`--failed` against run `ee17949e` now selects 55 of the 57 run-1 failed or blocked ids and leaves `lan-checks.rendered.timing` and `lan-checks.rendered.admission` to Phase 11. The 06-25 Task 1 verify script exits 0 and prints `run 2 recorded a0e0ad44-adde-4344-b584-75e7f99bc5e3 fail required 55 planned under D-49 lan-checks.rendered.timing,lan-checks.rendered.admission newly affected 1`. The Task 2 verify script still fails with `FAIL no passing line`, because no complete focused attempt has passed yet.

No binding changed. On `2b7809e` the asset-bindings (`modules=423 valid=180`), current-replay (`57 historical, 23 changed, 22 added`) and ac-08 (`rows=612 checked=301`) `--check` modes pass, so no rederivation commit was needed.

No-window checks, not phase evidence and with no on-screen run:

- Game-tests `36b44096-c449-4c38-9ce8-66ed5174a6e1` on `2b7809e`, `sourceChanged` false, from 03:52:42Z to 04:00:36Z: 23 of 23 passed. It ran `basic.strict-build`, `basic.pure`, `basic.repository` and the twenty `lan-checks` core, network, adapter and runner cases that the selector (`.local/temp/06-25-rr-select.cjs`) names against base `a4e4349` (lan-checks `da6d280c-4806-4cd2-afbb-4fb1d492e63d`, 20 of 20). The selector named no `prelaunch-source` or deferred Phase 4 recipe case.

Node tests: `phase06-drivers.test.cjs`, `game-tests/*.test.cjs` and `lan-checks/*.test.cjs` pass 183 of 183.

The next complete focused attempt (Run 2d) reruns the 55 run-1 ids that are not planned under D-49, plus the newly affected cases. The fresh full selected-set run stays with 06-15.

## Run 2d: focused attempt after repair round 6

These focused results are diagnostic. They are not the phase's final pass, and no case below receives Phase 6 credit from them. The P1–P4 judgments, the solo and four-role image judgments and the 18 handoff judgments stay pending for 06-15. Run 1, Run 2, Run 2a, Run 2b and Run 2c above are unchanged. The `.local/runs` artifacts are kept; 06-15 owns their cleanup after its final record.

| Field | Value |
| --- | --- |
| Invocation | `7f2e0db8-69de-47f9-b071-c8a0ec43aac9` |
| Newly affected invocation | `fc33997b-9fec-4eae-b2cf-b7464ffee63e` |
| Tested revision | `336c8549b1beb8a26e67c6e2e487a010b5a054bd` (clean worktree, `clean` true and `sourceChanged` false in both reports) |
| Review record | `.local/temp/phase06-review.json`: revision `336c8549b1beb8a26e67c6e2e487a010b5a054bd`, reviewed source `c7f85ba8c0d4650f95ade1c76356f2080cbd675b`, reviewer "gsd-code-reviewer (fresh and independent; repair round 6 review f3646c5); RR6-01 resolved by the orchestrator in 336c854 (plan text only)", status `clean`, reviewed range `a9ac95f..c7f85ba8c0d4650f95ade1c76356f2080cbd675b`. Between the reviewed source and the tested revision only planning records changed (`f3646c5` the round 6 review, `336c854` the plan amendment text) |
| Repaired range | `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d..c7f85ba8c0d4650f95ade1c76356f2080cbd675b` (repair rounds 1 to 6, with their re-review fixes) |
| Commands | `node src/godot-game/tools/game-tests/check.cjs --failed .local/runs/game-tests/ee17949e-45ed-4486-9915-dc0b7029cdf1/summary.json --review .local/temp/phase06-review.json`, then `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.rendered.hub-navigation --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop (one 3840×2160 physical monitor); each game client at 1280×720; PowerShell 7 (`pwsh`) on PATH for the run only. A read-only watcher logged every foreground change during both invocations. No user window was closed and no process was killed |
| Window minimize | Immediately before each invocation every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and checked with `IsIconic`. Before `--failed`: `2026-11-29T04:12:51.992Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground then `explorer` `Progman`. Before `--case`: `2026-11-29T07:05:54.208Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground `explorer` `Progman` |
| Foreground during the runs | Only owned Godot clients, the drivers' owned focus windows ("Owned LAN focus observation", "Owned foundation focus check"), the Windows desktop (`Progman`) and Idle held the foreground. No other process took it at any time. Rendered windows held it at about: solo and phase06 LAN 04:13:19–04:14:01, `gameplay-checks.rendered` 04:31:41–04:35:24, `lan-checks.rendered` 04:40:05–04:41:33, inspection 05:50:29–06:19:57, hub 07:06:43–07:08:30 |
| Timing | `--failed`: started `2026-11-29T04:12:52.416Z`, finished `2026-11-29T07:05:02.091Z` (10329.675 s). `--case`: started `2026-11-29T07:05:54.631Z`, finished `2026-11-29T07:08:40.657Z` (166.026 s) |
| Status | `--failed`: `pass`, 55 passed, 0 failed, 0 blocked of 55. `--case`: `needs_review`, 1 passed, 0 failed, 0 blocked of 1, with P1–P4 pending review (the runner exits 1 for `needs_review`) |
| Selection | `--failed` selected 55 required checks (`repairOf` `ee17949e-45ed-4486-9915-dc0b7029cdf1`): every run-1 failed or blocked id except `lan-checks.rendered.admission` and `lan-checks.rendered.timing`, which the catalog marks planned for Phase 11 under D-49 and its 2026-11-29 addendum. The three verification groups were narrowed to their failed members. `--case` selected the newly affected case below |
| Disk | D: had 16.4 GiB (16823 MiB) free before `--failed`, 3.9 GiB (3952 MiB) after it, 12.6 GiB (12898 MiB) after `.local/temp/build-*` was deleted, and 12.5 GiB (12817 MiB) after `--case`. `.local/temp/build-*` was deleted after each invocation. No `.local/runs` report was pruned (free space was above the 16 GB prune threshold before the run) |

### Newly affected selection

The selection used the read-only catalog `select()` in phase-end mode for phase 6 (`.local/temp/06-25-rr-select.cjs`), first with base `7eba9ade2305068f4fa3eb94bc9512f0b62ef4a4` (55 changed paths up to the tested revision), then, as a cross-check, with base `a9ac95f88a3f1b4cfe5b733ba707d6b038dad06d` (131 changed paths). Both select 160 cases, 47 of them tier 3. 46 of the 47 are run-1 failed or blocked ids. Tier-3 rows whose reason is "declared input changed" or "affected by …" were kept, and the 57 run-1 ids were removed. One case remains:

- `asset-pipeline.rendered.hub-navigation`: affected by inspection, asset-rendered.

Compared with Run 2c, one fewer case is selected because `lan-checks.rendered.timing` is now planned. Repair round 6 changed no rendered case beyond that deferral.

Exclusions, by name:

- **Planned under D-49.** `lan-checks.rendered.admission` and `lan-checks.rendered.timing` (run-1 failed ids, planned for Phase 11) and the eleven planned `.four-player` variants: `phase06.lan.population.four-player`, `phase06.lan.conflicts.four-player`, `phase06.lan.succession.four-player` and `lan-checks.rendered.browser.four-player`, `moving-join.four-player`, `walkers.four-player`, `timing.four-player`, `focus.four-player`, `guest-lifecycle.four-player`, `host-end.four-player`, `host-loss.four-player`.
- **Other planned cases that cannot be selected (`SELECTION_PLANNED`).** Treating planned cases as required shows 108 planned tier-3 cases that the changes would otherwise affect, against both bases: the thirteen D-49 cases above and the same 95 as in Run 2b and Run 2c, namely `asset-pipeline.heldout.H01` to `H13`, `H15`, `H19` to `H34`; the planned `asset-pipeline.UIH` cases of `HUB-NAV` (`loading`, `error`, `overflow`, `long-text`), `HUB-REGISTER` (8), `CHARACTER-PREVIEW.populated`, `WORLD-ITEM-PREVIEW` (6), `UI-FORMS-CONTROLS` (6), `UI-TEXT-STATUS` (8), `DATA-TEXT-INSPECTOR` (8), `AUDIO-AUDITION` (8) and `UI-FIXTURE-PREVIEW` (7); `asset-pipeline.rendered.audio-audition`, `asset-pipeline.rendered.packaged-relaunch`; and the planned acceptance procedures `A-01`, `A-05`, `A-22`, `A-23`, `A-27`, `A-38` and `A-47`. The four planned tier-2 cases `asset-pipeline.runner.prelaunch`, `runner.selection`, `acceptance.judgments` and `acceptance.artifacts` are also omitted.
- **Expected-blocked and deferred items.** `asset-pipeline.runner.prelaunch-source` (expected-blocked under D-46, scope decision 1) and the eight deferred Phase 4 recipe cases of scope decision 2 are tier 2, so they have no game window and are outside a rendered `--case` selection. None was run here.

Newly affected rendered cases: `asset-pipeline.rendered.hub-navigation`

### Groups

| Invocation | Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `7f2e0db8` | phase06.solo | 6 | 0 | 0 | 1 | 28.812 s |
| `7f2e0db8` | phase06.lan | 3 | 0 | 0 | 2 | 27.674 s |
| `7f2e0db8` | phase06.headless | 1 | 0 | 0 | 4 | 25.753 s |
| `7f2e0db8` | gameplay-checks.headless | 1 | 0 | 0 | 0 | 1018.816 s |
| `7f2e0db8` | gameplay-checks.rendered | 9 | 0 | 0 | 1 | 236.268 s |
| `7f2e0db8` | lan-checks.headless | 1 | 0 | 0 | 0 | 267.559 s |
| `7f2e0db8` | lan-checks.rendered | 10 | 0 | 0 | 6 | 97.955 s |
| `7f2e0db8` | asset-pipeline.headless | 3 | 0 | 0 | 0 | 4106.184 s |
| `7f2e0db8` | phase06.inspection | 18 | 0 | 0 | 1 | 1805.597 s |
| `7f2e0db8` | verification.rules | 1 (21 of 21 nested) | 0 | 0 | 0 | 1884.921 s |
| `7f2e0db8` | verification.engine | 1 (2 of 2 nested) | 0 | 0 | 0 | 782.868 s |
| `7f2e0db8` | verification.state | 1 (1 of 1 nested) | 0 | 0 | 0 | 26.786 s |
| `fc33997b` | asset-pipeline.rendered | 1 | 0 | 0 | 1 | 144.743 s |

The 18-case `phase06.inspection` group ran 1805.597 s within its 2660 s driver budget. Cases run by an inherited suite still report `durationMs` 0; their time is in the group wall time.

### Case outcomes

Passed in `7f2e0db8` (55): `phase06.solo.world` (1.184 s), `phase06.solo.movement` (2.427 s), `phase06.solo.inventory` (1.425 s), `phase06.solo.stash` (2.056 s), `phase06.solo.combat` (1.702 s), `phase06.solo.life` (3.185 s), `phase06.lan.population` (2.431 s), `phase06.lan.conflicts` (2.577 s), `phase06.lan.succession` (4.865 s), `phase06.headless.lan-privacy` (13.773 s), `gameplay-checks.core.permissions`, `gameplay-checks.rendered.tracer` (Critical, 5.148 s), `gameplay-checks.rendered.menu` (21.509 s), `gameplay-checks.rendered.directions` (30.010 s), `gameplay-checks.rendered.distance` (29.888 s), `gameplay-checks.rendered.world` (96.247 s), `gameplay-checks.rendered.lifecycle` (16.178 s), `gameplay-checks.rendered.focus` (10.531 s), `gameplay-checks.rendered.quit` (7.656 s), `gameplay-checks.rendered.resources` (5.193 s), `lan-checks.core.permissions`, `lan-checks.rendered.entry`, `lan-checks.rendered.browser`, `lan-checks.rendered.join-errors`, `lan-checks.rendered.profiles`, `lan-checks.rendered.moving-join`, `lan-checks.rendered.walkers` (Critical), `lan-checks.rendered.focus`, `lan-checks.rendered.guest-lifecycle`, `lan-checks.rendered.host-end`, `lan-checks.rendered.host-loss`, `asset-pipeline.content.native-permissions` (3958.039 s), `asset-pipeline.export.hub-consumer` (46.711 s), `asset-pipeline.export.portability` (101.095 s), `asset-pipeline.heldout.H14` (227.158 s), `asset-pipeline.heldout.H16` (204.504 s), `asset-pipeline.heldout.H17` (162.960 s), `asset-pipeline.heldout.H18` (334.906 s), `asset-pipeline.UIH.CHARACTER-PREVIEW.empty` (53.742 s), `.loading` (43.541 s), `.error` (64.188 s), `.partial` (64.269 s), `.overflow` (44.715 s), `.long-text` (44.866 s), `asset-pipeline.UIH.UI-COLLECTIONS.empty` (52.788 s), `.loading` (58.083 s), `.error` (58.928 s), `.populated` (50.385 s), `.partial` (59.871 s), `.overflow` (98.514 s), `.zero-one-many` (82.958 s), `.long-text` (62.154 s), `verification.rules`, `verification.engine`, `verification.state`.

Passed in `fc33997b` (1): `asset-pipeline.rendered.hub-navigation`, with P1–P4 pending review.

Failed or blocked: none in either invocation. Compared with Run 2c, every case that passed there passed again. R2c-1 (`lan-checks.rendered.timing`) was not run, because it is planned for Phase 11 under the D-49 addendum, as is `lan-checks.rendered.admission`. No required case in this attempt measures the 250 ms limit of 03-SPEC AC-07.

### Image identities from run 2d

All images are decoded 1280×720 PNG files. They are diagnostic history, not acceptance evidence. The `--failed` report holds 158 captures: 23 solo (`8d010191-…/solo/`), 15 phase06 LAN (`cc3fca7e-…/host/` 10, `guest-1/` 5), 88 inspection (`d3a691e9-…/inspection/`) and 32 inherited lan-checks (`5ecf0e9e-…/G2/` 19, `G3/` 13; four fewer G3 captures than Run 2c because the timing case did not run). Each case's record lists them with their hashes.

The P1–P4 hub captures of `fc33997b` are in asset-pipeline run `fcb8a4ee-9176-456f-9b9f-e47a36f7a212/hub/`. Among them:

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `rendered.hub-smoke-source-details.png` (P1) | 145600 | `1f2bc347eda09a085af30b68c30ab2349c2f117abb26439bd6e09d9bc61a96db` |
| `rendered.hub-smoke-category-0.png` (P2) | 130394 | `21441e7bb0282fef655345d6b3177cd77ba2a6e534e57be33db4a58a8670c752` |
| `rendered.hub-smoke-category-1.png` (P3) | 129282 | `485c840a215a89723bcec6d5a861ca173ab4092d0def214d8f6fff86371ec432` |
| `rendered.hub-smoke-death-step.png` (P4) | 79812 | `899638785b1932d432d9ad089bd38f4b3b425cfbbd6680ea6f3859ff10bd88d4` |

They stay pending review.

### Run 2d outcome

Run 2d passed: 0 failed and 0 blocked in `7f2e0db8` (55 of 55) and in `fc33997b` (1 of 1), on one revision. Pending human judgments stay pending and receive no credit. The fresh full selected-set run, P1–P4, the solo and four-role image judgments and the 18 handoff judgments stay with 06-15.

Focused repair checks passed on `336c8549b1beb8a26e67c6e2e487a010b5a054bd`: invocations `7f2e0db8-69de-47f9-b071-c8a0ec43aac9`, `fc33997b-9fec-4eae-b2cf-b7464ffee63e`

## Run 3: fresh full selected-set run (06-15)

This is the final selected-set run that local testing step 7 requires after the repairs. It ran once on the reviewed revision. The selected required cases passed except the nine rows scoped out before the run, so no second launch was made. Run 1 to Run 2d above are unchanged.

| Field | Value |
| --- | --- |
| Invocation | `31e62718-777d-47ea-a8c5-8facc7a2fa6a` |
| Tested revision | `aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04` (`clean` true, `sourceChanged` false) |
| Review record | `.local/temp/phase06-review.json`: revision `aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04`, reviewed source `c7f85ba8c0d4650f95ade1c76356f2080cbd675b`, reviewer "gsd-code-reviewer (fresh and independent; repair round 6 review f3646c5); RR6-01 resolved by the orchestrator in 336c854; commits after c7f85ba are planning evidence only (336c854, aa5682b)", status `clean`, reviewed range `a9ac95f..c7f85ba8c0d4650f95ade1c76356f2080cbd675b`. Between the reviewed source and the tested revision only planning records changed |
| Comparison base | `origin/dev` at `b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6` (fetched before the run, unchanged since Run 1), with 246 changed paths |
| Command | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 6 --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop (one 3840×2160 physical monitor), each game client at 1280×720. PowerShell 7 (`pwsh`) was on PATH for the run only. A read-only watcher logged every foreground change. No user window was closed and no process was killed |
| Window minimize | Immediately before the invocation every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and checked with `IsIconic`: `2026-11-29T07:19:28.294Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground then `explorer` `Progman` |
| Foreground during rendered work | Only owned Godot clients, the drivers' owned focus windows ("Owned LAN focus observation", "Owned foundation focus check"), the desktop (`Progman`) and Idle held the foreground while a game window was open: solo and phase06 LAN 07:20:52–07:21:34, `gameplay-checks.rendered` 07:40:50–07:44:36, `lan-checks.rendered` 07:51:43–07:53:12, inspection 09:44:02–10:13:33, hub 10:14:11–10:15:58. At 10:30:17–10:30:46 the Claude window, Explorer ("This PC") and the taskbar took the foreground while only no-window verification groups were running |
| Timing | Started `2026-11-29T07:19:29.469Z`, finished `2026-11-29T12:02:38.229Z` (16988.760 s) |
| Runner status | `fail`, exit 1: 155 passed, 9 failed, 0 blocked of 164, with P1–P4 pending review |
| Disposition | 155 passed. The 9 failures are the specifically blocked rows of repair round 3 scope decisions 1 and 2 (below). No other row failed or was blocked |
| Selection | 164 required checks: Critical smoke 2, phase baseline 38, declared input changed 45, affected regressions 79. 158 omitted without credit (below) |
| Disk | D: had 15353 MiB free at the start and 2283 MiB at the lowest point. A background sweeper deleted idle `.local/temp/build-*` folders (303 deletions; the idle threshold was lowered from 20 to 6 minutes at 10:24Z when free space fell to 2.9 GiB). Below 6 GiB it ran `06-prune-runs.cjs` (dry run, then `--apply`); this deleted only two unnamed reports older than 12 hours, one `asset-pipeline` (68 MB) and one `verification`, because every other report is named by the evidence or referenced by a named report. 3061 MiB was free after the run and the last build folders were deleted |

### Selection and omissions

The runner wrote its selection before work started. The 164 selected checks run in 20 groups (below). The omissions, by owner, receive no credit:

| Reason | Count |
| --- | ---: |
| Phase 11 owns the pending procedure | 37 |
| Phase 10, 9, 8 and 7 own the pending procedure | 5, 44, 25, 18 |
| Phase 5 owns the pending procedure | 25 |
| Phase 6 owns the pending procedure (`A-05`, `A-22`, `A-23`, `A-27`) | 4 |

The 37 Phase 11 rows include every D-49 case: `lan-checks.rendered.admission`, the two-player `lan-checks.rendered.timing` (D-49 addendum of 2026-11-29) and the eleven `.four-player` variants (`phase06.lan.population`, `conflicts`, `succession` and `lan-checks.rendered.browser`, `moving-join`, `walkers`, `timing`, `focus`, `guest-lifecycle`, `host-end`, `host-loss`). They were not run and get no Phase 6 credit. The others are `TEST-11`, `TEST-12`, `verification.platform`, the planned `asset-pipeline.runner.prelaunch`, `runner.selection`, `acceptance.judgments`, `acceptance.artifacts`, heldout `H01`, `H12`, `H13`, `H15`, `H21`, `H27`, `H28`, `H31`, the planned UIH rows `HUB-NAV.error`, `HUB-REGISTER.partial`, `CHARACTER-PREVIEW.populated`, `WORLD-ITEM-PREVIEW.populated`, `UI-TEXT-STATUS.long-text`, `AUDIO-AUDITION.populated`, `UI-FIXTURE-PREVIEW.populated`, and `asset-pipeline.rendered.audio-audition` and `rendered.packaged-relaunch`. **No case in this run measures the 250 ms limit of 03-SPEC AC-07.**

### Groups

| Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | ---: | ---: | ---: | ---: | ---: |
| basic | 4 | 0 | 0 | 1 | 75.559 s |
| phase06.solo | 6 | 0 | 0 | 1 | 29.006 s |
| phase06.lan | 3 | 0 | 0 | 2 | 27.888 s |
| phase06.headless | 6 | 0 | 0 | 5 | 31.375 s |
| phase06.packaged | 1 | 0 | 0 | 6 | 77.138 s |
| gameplay-checks.headless | 7 | 0 | 0 | 0 | 1032.707 s |
| gameplay-checks.rendered | 9 | 0 | 0 | 1 | 238.547 s |
| lan-checks.headless | 20 | 0 | 0 | 17 | 414.026 s |
| lan-checks.rendered | 10 | 0 | 0 | 6 | 98.546 s |
| asset-pipeline.headless | 62 | 9 | 0 | 10 | 6620.579 s |
| phase06.inspection | 18 | 0 | 0 | 1 | 1808.782 s |
| asset-pipeline.rendered | 1 | 0 | 0 | 1 | 144.745 s |
| verification.rules | 1 (451 of 451 nested) | 0 | 0 | 0 | 4153.077 s |
| verification.graph | 1 (27 of 27 nested) | 0 | 0 | 0 | 872.100 s |
| verification.engine | 1 (22 of 22 nested) | 0 | 0 | 0 | 937.119 s |
| verification.runner, pins, register, docs, state | 5 | 0 | 0 | 0 | 70.425 / 102.371 / 80.110 / 65.858 / 108.395 s |

`phase06.lan` launched a host and one guest (D-49). `phase06.inspection` ran 1808.782 s within its 2660 s driver budget. The asset-pipeline headless group ran 6620.579 s against its 150-minute limit (1.36×). Cases run by an inherited suite report `durationMs` 0; their time is in the group wall time.

### Case outcomes

Passed (155):

- **basic (4):** `basic.strict-build`, `basic.repository` (36.164 s), `basic.pure` (7.580 s; 213 of 213 Tier 1 tests, including the P01 and P02 clean and violation controls and E129–E133), `basic.headless` (11.675 s).
- **phase06.solo (6):** `world` (1.150 s), `movement` (2.426 s), `inventory` (1.486 s), `stash` (2.027 s), `combat` (1.694 s), `life` (3.166 s).
- **phase06.lan (3), host and one guest:** `population` (2.508 s), `conflicts` (2.639 s), `succession` (4.769 s).
- **phase06.headless (6):** `world` (1.726 s), `start` (1.602 s), `inventory` (0.806 s), `combat` (1.480 s), `lifecycle` (1.298 s), `lan-privacy` (11.976 s, host and three guests).
- **phase06.packaged (1):** 72.558 s.
- **gameplay-checks (16):** `core.authority`, `core.input`, `core.lifecycle`, `core.permissions`, `runner.integrity`, `runner.processes`, `runner.repeatability`; rendered `tracer` (Critical, 5.187 s), `menu` (21.643 s), `directions` (30.097 s), `distance` (30.735 s), `world` (96.824 s), `lifecycle` (16.471 s), `focus` (10.591 s), `quit` (7.807 s), `resources` (5.175 s).
- **lan-checks (30):** the 20 core, network, adapter and runner cases (including `core.permissions` and `network.four-peer`), and rendered `entry`, `browser`, `join-errors`, `profiles`, `moving-join`, `walkers` (Critical, walking in turns), `focus`, `guest-lifecycle`, `host-end`, `host-loss`.
- **asset-pipeline headless (62):** every selected case except the nine below, including `content.native-permissions` (3962.505 s), `content.census` (271.703 s), `hub.source` (499.983 s), `hub.lifecycle` (488.075 s), `export.hub-consumer` (47.792 s), `export.portability` (102.500 s), `export.profile-boundaries` (47.623 s) and `export.feasibility` (55.862 s).
- **phase06.inspection (18):** `heldout.H14` (227.726 s), `H16` (204.616 s), `H17` (163.309 s), `H18` (335.286 s); `UIH.CHARACTER-PREVIEW.empty` (54.064 s), `.loading` (43.612 s), `.error` (64.264 s), `.partial` (64.400 s), `.overflow` (44.887 s), `.long-text` (44.838 s); `UIH.UI-COLLECTIONS.empty` (52.814 s), `.loading` (58.427 s), `.error` (58.951 s), `.populated` (50.525 s), `.partial` (60.054 s), `.overflow` (98.499 s), `.zero-one-many` (82.832 s), `.long-text` (62.188 s).
- **asset-pipeline.rendered (1):** `rendered.hub-navigation`, with P1–P4 pending review.
- **verification (8):** `rules`, `graph`, `engine`, `runner`, `pins`, `register`, `docs`, `state`.

Specifically blocked rows (9), recorded with their original results and not credited:

| Case | Original result | Owner and reason |
| --- | --- | --- |
| `asset-pipeline.runner.prelaunch-source` | `unrelated-passing-case` | Expected-blocked under Phase 5 D-46; the fix-proof control needs CR-01 commit `ef9e58c`, which exists only on `feature/04-asset-production` (scope decision 1). Phase 11 (TEST-12) |
| `asset-pipeline.audio.feasibility` | `CAPTURED_ROOT_REQUIRED … extract-audio.py accepts outputs only below the checkout folder .phase4` | Deferred Phase 4 recipe case (scope decision 2), D-43/D-46 relocated-tree provenance work |
| `asset-pipeline.media.conversion` | `CAPTURED_ROOT_REQUIRED … extract-media.py accepts outputs only below the checkout folder .phase4` | Same |
| `asset-pipeline.media.scale` | `CHILD_FAILED common.bow portable-scale {"code":1}` (missing `tools/phase4/extract-media.py`) | Same |
| `asset-pipeline.bodies.b-wide` | `CHILD_FAILED common.bow body-source-b {"code":1}` (missing `production/phase4/bodies-b.zip`) | Same |
| `asset-pipeline.bodies.complete-fit` | `CHILD_FAILED common.bow body-source-b {"code":1}` | Same |
| `asset-pipeline.buildings.defense-state` | `CHILD_FAILED common.bow defenses-guard-source {"code":1}` (missing `production/phase4/main-buildings.zip`) | Same |
| `asset-pipeline.export.profile` | `RESOURCE_MISSING … checkpoints/04-02-entry-93386745/manifest.json` | Same |
| `asset-pipeline.export.layout` | `EXPORT_SOURCE_CASE …/src/core/obj/ExportDebug/net10.0/.NETCoreApp,Version=v10.0.AssemblyAttributes.cs` | Same |

Each of the nine failed in 1–2 s with the cause named in the scope decisions; none ran its recipe. Replay one with `node src/godot-game/tools/game-tests/check.cjs --case <id> --review .local/temp/phase06-review.json`.

### Image identities from run 3

All 173 captures, 158 in the invocation and 15 in the hub run, are decoded 1280×720 PNG files (checked from each IHDR). The invocation's sub-run folders are `52d77d2c-611e-4b50-8c97-01953928d76e` (solo, 23), `1ba3d2be-c464-4be0-98d5-69af39fb2980` (phase06 LAN: `host/` 10, `guest-1/` 5), `dc445216-7a23-4215-bf31-8c1a99f5ec95` (inspection, 88) and `471f751f-a28a-4041-9e18-573afbbfa6f4` (inherited lan-checks: `G2/` 19, `G3/` 13). The phase06 headless group is `46524436-897e-47e4-8d1b-3ca0375879c6` and the package group `30d96b22-d4a3-4612-857e-64dda5833c59`. Each case's record lists its captures with hashes.

Solo and LAN captures:

| Image (relative to the invocation directory) | Bytes | SHA-256 |
| --- | ---: | --- |
| `52d77d2c-…/solo/draw-world-walked-1.png` | 51331 | `b33bd432277636079eea3d83720458af3aa9ddaf64e9577cc715cf53bea6a59c` |
| `52d77d2c-…/solo/draw-movement-sprint-2.png` | 52504 | `59149c7580e92e391f9094bd5088775f3f494630ac7c60d1e14864c83404c46d` |
| `52d77d2c-…/solo/draw-movement-air-3.png` | 52574 | `3a393a31cd5c5357cd2185dff1624d445c33abdff978ec0de5f60a7a9cc1e6fd` |
| `52d77d2c-…/solo/draw-inventory-equipped-4.png` | 78891 | `7844779a9c8d34a972502d87ffbce8ca57e57206229d4a4d2899c263f3b16d38` |
| `52d77d2c-…/solo/draw-inventory-nested-5.png` | 94700 | `97acd1534e94ebeb153d4441bcc65cb1594a5b4ab06430896bf30c2e62dfdb05` |
| `52d77d2c-…/solo/draw-inventory-split-6.png` | 107898 | `bb3c6949bf72e7de2928b1970e7832f797cf8072d34224a00c08616f067acd17` |
| `52d77d2c-…/solo/draw-inventory-rotated-7.png` | 90576 | `4818a00e72374145809ac341dc14d208d31dccb146b29804d7d6cfa4c97946cc` |
| `52d77d2c-…/solo/draw-nearby-outline-0-8.png` | 106494 | `23e7902b95d1eb858084e71bae5dc493aa15fc85f3c26a59a4fd2e5565fd47b2` |
| `52d77d2c-…/solo/draw-nearby-outline-1-9.png` | 108696 | `83a7238b5fa3f1c24aef78b4d56a6d48942fb74afe9bbdea8d188d9a9f744d10` |
| `52d77d2c-…/solo/draw-stash-first-10.png` | 106038 | `aa7392ab62ce9766cd806f534f79e68c2873e10f38f439e60b4020ad3637dfeb` |
| `52d77d2c-…/solo/draw-stash-next-11.png` | 94534 | `30638429b7dda35871b55c55d071570e9b46ac76783cb56bf19c20e77a9e80c5` |
| `52d77d2c-…/solo/draw-stash-withdrawal-12.png` | 107714 | `22d076d4c6b03fe651d360b515188473fd9b564a62fdf32a74fa84e7b49c6e14` |
| `52d77d2c-…/solo/draw-stash-out-of-range-13.png` | 52542 | `9db5664fcf79b49215a45959ccf55ab57ee94239957a69eab9c4a334b08b34ed` |
| `52d77d2c-…/solo/draw-combat-ready-14.png` | 48017 | `3ab2faf49f252e73ff1d9938d4816b78616f80dab207f4538e86c87f36c646a2` |
| `52d77d2c-…/solo/draw-combat-fired-15.png` | 47623 | `b71af3d1435e0f330b213f2a6e4881f55d39448fa16702f1f33cbcb654ae766b` |
| `52d77d2c-…/solo/draw-combat-empty-16.png` | 50645 | `5067d376b70e65a6f59a4be47395223753156a70745d8a8cab4c08f2dd2fc9bf` |
| `52d77d2c-…/solo/draw-combat-broken-defense-17.png` | 51306 | `4bc3f936c2a17f345d0cceef0cdf43e1a9a321efbef2193a991b4fdc15d40efe` |
| `52d77d2c-…/solo/draw-life-death-18.png` | 31167 | `a3fa48a804a1d174dbd104d8358368ec6425dcd6e5e8a5b91cff9eab0fe40d9f` |
| `52d77d2c-…/solo/draw-life-ready-19.png` | 27262 | `dd4aa8d5c029cda3015cb6d2929d962d8148dc7df65bae24e0db25b8b8be0fd9` |
| `52d77d2c-…/solo/draw-life-transfer-20.png` | 54661 | `83cffb0b4f077e081557a496839c851562477e1c9b5b7d3365ffc56873da3c5e` |
| `52d77d2c-…/solo/draw-life-cleanup-21.png` | 54661 | `83cffb0b4f077e081557a496839c851562477e1c9b5b7d3365ffc56873da3c5e` |
| `52d77d2c-…/solo/draw-life-distant-death-22.png` | 27552 | `14c9a0bdbd82c07aa15ceb3bea10355d174f8af2bc95e5c6101dfa5086ec52d1` |
| `52d77d2c-…/solo/draw-life-distant-cut-23.png` | 54640 | `74d2a6190d63c4029d1d71f7cf29c36498030149c87731304d277cad2fd90708` |
| `1ba3d2be-…/host/draw-population-host-1.png` | 59762 | `109e6233bfa6ea2d592c33bae62af420277c01c42ebe9d30ac8f6c11dbc59db9` |
| `1ba3d2be-…/guest-1/draw-population-guest-1-1.png` | 54260 | `3022ae49e5f48221a847ed8af9cf917ea8c20c35f06a1e4df8489a50d54e62ba` |
| `1ba3d2be-…/host/draw-conflict-original-host-2.png` | 116491 | `8a91f9344ee2cc95ef18fc1629dc54a76afdb755f6221ae725b5dd9ac7781027` |
| `1ba3d2be-…/guest-1/draw-conflict-original-guest-1-2.png` | 112581 | `478797f766266142163cdce1505dd330da4358f16cdd8c7f74752c2d34e721fc` |
| `1ba3d2be-…/host/draw-conflict-current-host-3.png` | 119013 | `d598632dc263cbe27f962386cd2925a251664bbbc55d04d0600c7d2e7e1710d2` |
| `1ba3d2be-…/guest-1/draw-conflict-revoked-3.png` | 55658 | `0ed1425c8c715ca86b7b7e83369eec4678dc89a0918c87474591a81dc0f82c01` |
| `1ba3d2be-…/guest-1/draw-conflict-current-guest-1-4.png` | 55687 | `98824cfcd28f3365c610dc22c95b6e373f16747d482f5fe4263c7f56a9b9f481` |
| `1ba3d2be-…/host/draw-succession-death-4.png` | 45036 | `8eb12e1535478da0e7e3213f5c891982f9d0655d50e837a81a6c68a23d233aa8` |
| `1ba3d2be-…/host/draw-succession-next-5.png` | 43283 | `b5ef5a4ff035ff140b0a50021502b9a0c95e80eb48bc16e05d3489e008b4f918` |
| `1ba3d2be-…/guest-1/draw-succession-current-guest-1-5.png` | 56096 | `f5aef874de3805ef773c515ec5181a755e48ec53c6e7ad06ec6f37c61400b60f` |
| `1ba3d2be-…/host/draw-succession-lost-6.png` | 50142 | `5ac61720b604bd9105102b12670ce19ddd4bba307cc732cfc154be8fda3d9b4c` |
| `1ba3d2be-…/host/draw-succession-previous-7.png` | 43524 | `b153d3ed63a04cc808cc5c81e1801f23780f8edb77799683cd1c198d2c9cf7d0` |
| `1ba3d2be-…/host/draw-succession-chosen-8.png` | 42282 | `e4ded32138d92a934964ecc2d1d61ceb90730cff5b4d722cd8eec4cc0bce9bba` |
| `1ba3d2be-…/host/draw-succession-transfer-9.png` | 69627 | `2a5a3c3ce8dc6ef86353a3c61325085efd1189a50e7f77942aae38788cdcc8db` |
| `1ba3d2be-…/host/draw-succession-current-host-10.png` | 69648 | `7a2b2648a77b96e614dc0c3ce58d6e3ac24a4dae4aa5a7477583725330bf728c` |

Inspection captures reviewed below (one or more per handoff case; the other 69 are in the case records):

| Image (relative to the invocation directory) | Bytes | SHA-256 |
| --- | ---: | --- |
| `dc445216-…/inspection/heldout.H14-empty-corpse.png` | 100561 | `74b331019272ba0af747b9a545ab6376ab3afe6211306510f1538e35c56ab692` |
| `dc445216-…/inspection/heldout.H14-nonempty-corpse.png` | 101143 | `b7f3e8526651266d2f216a320fb92c67762081cccd923ae89ff6f2057cd88a17` |
| `dc445216-…/inspection/heldout.H16-step-nonuniform-jump.png` | 97633 | `3db265281f56f380ba21cb038e79f9493737f31664657d95937d6501468cbf0a` |
| `dc445216-…/inspection/heldout.H17-restore-silent-corpse.png` | 96746 | `1864f3c62dcd736b8b92ca319611f1bfaec645c2495959c52f38d57338e22981` |
| `dc445216-…/inspection/heldout.H18-replace-body.png` | 94344 | `92e98ba2d71695e0bbd7a3eb7490af738d7f1a582de811922c50a306cb40526c` |
| `dc445216-…/inspection/UIH.CHARACTER-PREVIEW.empty-unavailable-character.png` | 64964 | `07c52f3db68d37b148fe86d9408806da728e5b2f579a48173a325cc0930b6999` |
| `dc445216-…/inspection/UIH.CHARACTER-PREVIEW.loading-current-character-loading.png` | 72695 | `0b239ff32d1955a28a078d9320961d6d7dbfb80606ac38180aad9014a97ac9c6` |
| `dc445216-…/inspection/UIH.CHARACTER-PREVIEW.error-failed-character.png` | 76986 | `4cff57d1392bd86d522a6a9cc7285fbeb00ec76bda511d9e193228dbb4c0c37d` |
| `dc445216-…/inspection/UIH.CHARACTER-PREVIEW.partial-restored-character.png` | 91248 | `b0d718f6fd269d9e1c29863606061d056f4aa81139e39ca90c3b0e6d8a21a177` |
| `dc445216-…/inspection/UIH.CHARACTER-PREVIEW.overflow-reach-overflowed-transport.png` | 88386 | `225e111eabe90fa7cfa836381d3edeaac9e89c7e261e19ed281b4ca2511ae8ca` |
| `dc445216-…/inspection/UIH.CHARACTER-PREVIEW.long-text-long-character-provenance.png` | 109702 | `9a8bcebb334cd1cb45ee6416dae16bf06ec3052cc5b6591f1272efce62f1b44d` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.empty-show-empty.png` | 112856 | `6f5d4a77e62eb0e954b2c83dbb808e45aef21ce7e09d0ced87ebe8dd99a6adf6` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.loading-show-loading.png` | 112873 | `f26ba2ff64ade510b5a26a36900f6a57c9a909ec03b3219e62bc3961763b2f11` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.error-show-error.png` | 111322 | `993b08884c1891604abefe75fde8f28f1ef682d66f83dc2d0a37d44590e5ef9c` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.populated-show-normal.png` | 112675 | `da2e51cdd24c4e0fb93cd334df978ea97cad6f4d40d36d950b893f6d27929f80` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.partial-show-partial.png` | 112415 | `e52b9401c907005f941b82e9ee3a7d6471d5a4305eae0c90cbe8f4b6a5acf3fa` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.overflow-scroll-overflowed-inventory.png` | 106564 | `92b58601e671ecdc68f1a3d1b32cf7faa38a1dcb29b26d13b18bacbf9ba0bf03` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.zero-one-many-show-one.png` | 111847 | `98515767b384f42846b2b4c9c3e4de37f7fe9ac564d51f7322d0927d401f1d07` |
| `dc445216-…/inspection/UIH.UI-COLLECTIONS.long-text-show-long-text.png` | 117789 | `6b7038b43e9d034f26b4effd83d35ddb99b50547313012eab6220318f71c740a` |

The P1–P4 hub captures are in asset-pipeline run `93cef13e-702c-4ceb-8227-1fa48159d5f8/hub/`:

| Judgment | Image | Bytes | SHA-256 |
| --- | --- | ---: | --- |
| P1 | `rendered.hub-smoke-source-details.png` | 145512 | `ed80941480719966eb955a77e4f49bae013807cbd0055c97b579aa00d96b304e` |
| P1 | `rendered.hub-smoke-category-6.png` | 130459 | `c32505ab02064baf1b435c03982e164fdc79615ba372c73e75e6c45c5fe06c2e` |
| P1 | `rendered.hub-smoke-category-7.png` | 131083 | `41ec8965e641797565b9668a59980c6dd0fadf763a5d2c5a37c3bc1954d56908` |
| P2 | `rendered.hub-smoke-category-0.png` | 130464 | `ac58efb82d19c02195ba5bd74887c19f3d72f49bb221b88d0dd978c7e8095a59` |
| P2, P3 | `rendered.hub-smoke-category-3.png` | 136378 | `b4a2e0c17acb1484b3deaa1102c054b0d4cb3212307e2cc8ff6f11172c13681e` |
| P3 | `rendered.hub-smoke-category-1.png` | 129503 | `6864432fe55aee4f6b08e0fc0f0f6a2430520414704d4456bfa868dd2ca15776` |
| P3 | `rendered.hub-smoke-category-2.png` | 142276 | `3feb98619b8fd51a566c171230d76ce83bced74b7ee4cd704bed3c621a3032bd` |
| P3 | `rendered.hub-smoke-category-4.png` | 141783 | `f776f051f8270a64333c9f9ee838ed7a27ec970c2c797da738981c91a714cef4` |
| P4 | `rendered.hub-smoke-death-step.png` | 79804 | `bec70acb72e66fdcd8ad73d13ae307d63bfcaae24b8e57784825e32ccc3c096e` |
| P4 | `rendered.hub-smoke-death-retired.png` | 79722 | `dc3e9aa58beb83e0dc546f4c231286047de5df96b3b3f97072510ebac9cc3e5d` |

### Agent image inspection (findings, not judgments)

The 06-15 executor (an AI agent) opened 14 of the 23 solo captures (world, all four inventory, three stash, three combat and three life captures), five of the 15 phase06 LAN captures, the 19 inspection captures listed above (at least one for each of the 18 handoff cases) and two hub captures (P1 `source-details`, P4 `death-step`), at their native 1280×720 size, and compared them with the case contracts in [06-SCENARIOS](06-SCENARIOS.md), [06-UI-SPEC](06-UI-SPEC.md) and the [04-SCENARIOS](../04-asset-production/04-SCENARIOS.md) handoff intents. These are observations. They do not pass or fail a case, and they are not the creator's qualitative judgments.

Solo (`52d77d2c`):

- **Fixed since run 1.** `draw-inventory-equipped-4` shows all eleven equipment slots with their labels above the icons (Headwear, Face, Torso clothing, Legs, Body armor, Gloves, Boots, Backpack, Belt, Left hand, Right hand). The top-right help text fits ("Shared stash in reach. Rest is unsafe with an enemy nearby."), and the hotbar shows "Slot 1 / empty" without truncation. No "Opening inventory…" row remains.
- `draw-inventory-split-6` shows the split dialog with "Moving 3 · Remaining 3" and the food reference "Slot 1 · 6" in the hotbar; `draw-inventory-rotated-7` shows "Slot 1 · 3" and the 9-arrow stack laid horizontally. In the nested and rotated views the open bag windows cover the carried storage behind them, and the bag's "Carried / Small backpack · Depth 1" caption wraps under the first item.
- `draw-stash-first-10` and `-withdrawal-12`: "Nearby inventories · Stash · foundation.stash", page "1 of 2"; Money changes from 0 to 100 and Load from 8.02 kg to 8.12 kg, and the coin stack moves to the shirt. The page field overlaps the "Previous" button and "Next" overlaps "Go to page". The "100" quantity labels on the coin icons are cut at the left. `-out-of-range-13` reads "Shared stash out of reach."
- `draw-combat-ready-14`, `-fired-15` and `-empty-16` (bow seed): the controlled survivor is drawn as a plain yellow rectangle with a small marker, not a body sprite, while the HUD shows the bow and arrows. In `-broken-defense-17` the survivor sprite is drawn again; the captures do not show a living-versus-destroyed difference that the agent could identify at this scale.
- `draw-life-ready-19`: the spectator panel clips "Previous teammate" to "Previous teamm" and the panel uses a different typeface from the HUD. `draw-life-transfer-20` shows "Control transferred · survivor-08", naming the survivor by its identifier. **`draw-life-transfer-20` and `draw-life-cleanup-21` are byte-identical (same SHA-256)**, so the expired empty pile is not distinguishable in the cleanup capture; the case passed on its recorded state, not on this image.

LAN, host and one guest (`1ba3d2be`):

- **Fixed since run 1.** The roster reads "Hosting · 2/4 players", "P1 (You) · Host", "P2 · Guest 1" on the host and "Connected · 2/4 players", "P2 (You) · Guest 1" on the guest; names are distinct, and the P1/P2 labels sit above different bodies.
- `draw-population-*-1`: only two survivor bodies can be told apart near the camp at this scale, so the eight bodies of the scenario contract cannot be counted from the image.
- `draw-succession-next-5`: "Following P2 · Guest 1" with the P2 row highlighted; the "Previous teamm" clipping repeats.

Handoffs (`dc445216`), all 18 cases:

- Every inspection capture contains a third-party performance overlay in the top-right corner (GPU, MEM, CPU, RAM, "D3D12 60 FPS"), drawn into the game window by a monitoring tool on the development PC. The solo and LAN captures do not show it. It covers part of the title area in every handoff and hub image.
- The title renders as "KingdomZombies ù Resource inspection": the pixel title font draws the "·" separator as "ù".
- H14 (`empty-corpse`, `nonempty-corpse`): the empty and nonempty corpses differ (the nonempty one carries items), but the corpse is about 35 pixels wide in a 690-pixel preview. A list tooltip covers the selected row in both captures.
- H16 (`step-nonuniform-jump`): the CH-01 walk frame is large, clean and pixel-registered against the control column.
- H17 (`restore-silent-corpse`): one corpse, matching the earlier capture; no replayed effect is visible.
- H18 (`replace-body`) and CHARACTER-PREVIEW `partial`/`overflow`: at 8× zoom the body runs past the bottom of the preview surface and is cut at the feet.
- CHARACTER-PREVIEW: `empty` shows "0 results — No resources match. Clear the filter or choose another category." and an empty preview; `loading` shows "Loading content/fixtures/audio-states.json…" and "Pack incomplete — Loading" with an empty preview; `error` shows "Error — CH-06; choose Recheck resources" in the header and an empty preview with no message inside it; in `partial` the header still reads "Error — CH-06" while the preview shows the restored body; `long-text` shows the full JSON details in a scrolled box that overlaps the obligation line below and shrinks the preview, which cuts the body.
- UI-COLLECTIONS: each state is a text layout example ("Inventory — empty · inventory.empty", "… loading", "… error", "… partial", "Own inventory and HUD · inventory.normal", "Inventory — one"). The state message line ("Partial data: food reference 4 is unbound…", "Loading inventory sample — waiting for c…", "! inventory.example: content/ui/inventory.j…") and the HUD line ("… Day 3 · 18:00 · Nigh…") are cut at the right edge of the library viewport. `overflow` shows the horizontally scrolled view with the row starts hidden.
- Hub P1 (`source-details`): with details shown the preview shrinks and the CH-01 body is cut at the waist. P4 (`death-step`): the FX-08 death effect is a few pixels in an empty preview.

### Pending judgments

These stay pending and receive no credit until the creator records them, citing this invocation, checkpoint and image:

- P1–P4 for `asset-pipeline.rendered.hub-navigation` (images above; the runner reports `needs_review`).
- The qualitative judgment of the solo and host-plus-guest captures against the approved UI (06-UI-SPEC), including the findings above.
- The qualitative judgment of each of the 18 handoff checkpoints against its approved contract.

### Run 3 outcome

Run 3 is the phase's fresh full selected-set run on the reviewed revision `aa5682b`. 155 of 164 checks passed, 0 were blocked, and the 9 failures are the specifically blocked rows of scope decisions 1 and 2 named before the run. No repair followed. The four-player rendered LAN cases, lobby admission and both timing proofs belong to Phase 11 under D-49 and were not run. P1–P4 and the creator's image judgments stay pending.

Fresh phase-end run recorded on `aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04`: invocation `31e62718-777d-47ea-a8c5-8facc7a2fa6a`, 155 passed, 9 specifically blocked, 0 other failures.

## Gap closure 06-26

The creator decided on 2026-11-30 (chat) to fix the three visual defects that 06-VERIFICATION human items 3–5 record from the Run 3 images, to make the settled-view gate catch their defect classes, and to record [D-50](06-CONTEXT.md#release-acceptance-procedures-owned-by-phase-6) for A-05, A-22, A-23 and A-27. This section records each cause, its proof, the fix and the diagnostic runs. The runs are diagnostic only: their review record was a temporary `"reviewer": "diagnostic only (not a review)"` file, deleted afterwards, so they give no Phase 6 credit. A fresh review, a focused rerun and the 06-26 summary follow.

### Causes and proofs

Each cause was proven from the Run 3 records (invocation `31e62718`, solo `52d77d2c`, LAN `1ba3d2be`) before any source changed.

1. **Covered controls (stash pager, spectator row, and two more found by the new gate).** Godot never draws a control smaller than its themed minimum size: 20 px text with 16 px button side padding, and a four-character text field. The hand-written widths were smaller, so each control grew and a later sibling drew over it. The drawn rects in `draw-stash-first-10.json` are Previous 824–934, page field 912–1004, Go to page 1046–1177 and Next 1154–1238 (requested 84, 58, 105 and 84 px). In `draw-life-ready-19.json` and LAN `draw-succession-next-5.json`, Previous teammate is 38–273 and Next teammate 228–418 (requested 176 and 180 px at x 14 and 204), so "Previous teamm" was not clipped by its own rect but covered by Next teammate. The same scan over all 38 Run 3 solo and LAN control records found two more pairs of interactive siblings that overlap: Close inventory (1090–1260 × 116–160, past the panel edge at 1256) over the nearby target button (155–195) by 5 px, and in every open bag window the 123 px Close bag over the move grip (Bag_58: grip 344–517, Close bag 504–627, past the 256 px window).
2. **Why the gate passed them.** `FoundationDrawObserver.ObserveControl` compared a control's text with its own rect. Because Godot had already grown that rect to fit the text, the check never fired. It did not consider a sibling drawn on top or the panel edge, and `settledView` had no overlap rule.
3. **Bow-seed placeholder.** In a normal session the authored appearance layer (`FoundationAppearance`) builds one subject per frame and stays hidden until every subject exists. Until then `FoundationView.ProjectRoster` draws the Phase 2 placeholder body, and the hostiles (drawn only by that layer) are absent. `draws.ndjson` of the Run 3 bow session (from frame 394) shows 1, 2, … 11 subjects built and the layer visible from frame 404, about 360 ms after the session's first frame. `combat-ready-14` was taken at frame 396 (3 built, all hidden) and `combat-fired-15` at frame 400 (7 built). `combat-empty-16` (frame 467) already shows the authored survivor and the bowman. The 06-15 note that `-empty-16` showed the placeholder was wrong. `inventory-equipped-4` (6 built) and `nearby-outline-0-8` (9 built) were also taken during the build, behind the open workspace. Every other Run 3 capture has all world actors and corpses built and visible. **The game is right once the build completes; the captures were early,** and nothing in the settled-view gate waited for the build. Each run start shows the placeholder for about 11 frames.
4. **The arrow in flight.** Both stationary melee hostiles stand on the survivor's position (the overlapping-target fixture of the stash case), and an arrow stops at the first eligible hit. The arrow therefore exists for one committed frame: frame 399 in Run 3, frame 417 in `cb25e265` and frame 402 in `f98b9107`, where it is drawn visible at screen (645, 532) beside `fixture.melee-a`. The hostile bowman's arrow exists for two frames (478–479 in `f98b9107`). A capture is written on a draw after the frame its predicate matched, so no fixed capture can hold the arrow in flight with this fixture. The fixture and the capture timing were left unchanged.

### Fixes

| Commit | Change |
| --- | --- |
| `f357bcb` | `ObserveControl` reports `interactive` (a button or text field). An interactive control is also clipped when a later visible interactive sibling intersects it or when it leaves a panel parent (0.5 px tolerance). `settledView` also rejects a run-layer text without the `interactive` flag; two visible interactive run-layer controls with the same parent whose rects intersect by more than 0.5 px; and, when a draw has a phase06 World, any world actor or corpse without a visible authored node. Every solo and LAN picture goes through `settledView`, so each shot now also waits for the built appearance. `SettledView_OverlappingOrPlaceholder_Rejected` (9 subtests) uses the recorded Run 3 rects and the bow build-up. Six of its nine subtests (and so the parent test) fail against the previous `settledView`, and all nine pass now |
| `aa7d9c9` | Rows are laid out from the controls' combined minimum sizes (`Flow`). The stash pager uses compact 8 px button padding and a two-character page field, with Next at the column's right edge. The nearby list pager is placed the same way. The spectator card widens to fit Previous teammate and Next teammate side by side, and the follow text and the teammate list for up to three teammates start under the row. Close inventory is right-aligned inside the panel and the nearby target button moves below it. Bag windows are at least 352 px wide, and the move grip ends 8 px before Close bag, which is right-aligned inside the window |
| `50310c5` | The first diagnostic run (`cb25e265`) drew the pager total "of 2" at 27×91 px under the row. A label created through `TextLine` enters the tree word-wrapped and keeps its wrapped minimum size for that frame. `Caption` now creates the label unwrapped |
| `e81c4de` | D-50 in 06-CONTEXT; 06-VERIFICATION human item 8 and the Gate 2 omission line cite it |
| `7dd67b9`, `66d01ce` | The first no-window gate (`528d2286`) failed five cases on one cause: the new engine calls in `Obstructed`, `Flow`, `Compact`, `Caption` and the spectator `Arrange` had no engine access permit in `EngineAccessPolicy`. `Obstructed` became an instance method guarded by `RequireThread`, and all five methods became presenter permits by path, type and signature. A first attempt that added `Obstructed` to the `FoundationDrawObserver` production method list failed `lan-checks.core.permissions` (`84ed13d9`), which pins that list exactly, so `66d01ce` moved it to the presenter permits |
| `af344c5`, `f9adc4f`, `e72de25`, `f1c4a1c`, `5dd6169`, `5aa0ef1`, `8406518` | Rederivations: current producer replay with the two producer `registries.spans.sha256` rows, then the ac-08 bindings, after each source change. `asset-bindings --check` passed without a write. `FoundationRoot.cs` did not change, so no identity closure was needed |

Node names, copy and actions are unchanged. The copy contract's "Previous page", "Next page" and "Page {current} of {total}" still read "Previous", "Next" and "of {total}", as before this plan.

### Diagnostic runs

All three runs used `node src/godot-game/tools/game-tests/check.cjs --case phase06.solo.world,phase06.solo.movement,phase06.solo.inventory,phase06.solo.stash,phase06.solo.combat,phase06.solo.life,phase06.lan.population,phase06.lan.conflicts,phase06.lan.succession --review .local/temp/06-26-diag-review.json` on a clean tree, on Windows 10 Enterprise LTSC 2021 at 1280×720 with a host and one guest for LAN (D-49). Immediately before each run every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and confirmed with `IsIconic`.

| Invocation | Revision | Result | Sub-runs |
| --- | --- | --- | --- |
| `cb25e265-aa92-4b6b-9cfb-b8fc6db6ac42` | `f9adc4ff73d768a3a6e2dfad0aa12b4c6adf9ffd` | 9 of 9 passed (02:09:37–02:10:56Z). Minimize: `claude.exe pid=32484 hwnd=58984652 IsIconic before=False after=True`, foreground then `explorer`. The images showed the misplaced pager total, which `50310c5` repaired | solo `c3c6e542-51b6-48b1-b0eb-6649ec3e48c2`, LAN `6082d12a-0c11-49d8-a5d5-eafe970e799d` |
| `f98b9107-c686-4f21-b3a9-a83787549369` | `f1c4a1c5cd42732570f00f2c076f571a0ebf2605` | 9 of 9 passed (02:13:44–02:15:00Z): `world` 1.227 s, `movement` 2.521 s, `inventory` 1.534 s, `stash` 2.137 s, `combat` 1.963 s, `life` 3.211 s, LAN `population` 2.466 s, `conflicts` 2.654 s, `succession` 4.937 s. Minimize: `IsIconic before=True after=True`. The source then gained only the engine access permits (`7dd67b9`, `66d01ce`), so a final run followed | solo `0f30a372-708f-4783-a228-095d6b7ed24c`, LAN `ba1f320a-1dce-440d-9b9c-eb03b758289a` |
| `44c26c6b-2059-42a3-848e-36390b1a8df6` | `840651862a9ed99f7744b30d2e97a6b914c1871c` (final source) | 9 of 9 passed (05:34:25–05:35:43Z): `world` 1.171 s, `movement` 2.428 s, `inventory` 1.565 s, `stash` 2.152 s, `combat` 1.963 s, `life` 3.156 s, LAN `population` 2.439 s, `conflicts` 2.575 s, `succession` 5.230 s. Minimize: `claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground `explorer` | solo `4989fd1d-697c-425c-965c-f82e4436ac47`, LAN `ae85d03b-6dd4-4570-aa6b-069a7a011965` |

Recorded rects in `f98b9107` and again in `44c26c6b`, with every visible run-layer control `clipped` false and no two interactive siblings overlapping: Close inventory 1078–1248 × 116–156; nearby target 158–198; pager row at y 202–242 with Previous 824–918, page field 926–988, Go to page 1031–1146 and Next 1180–1238; Previous teammate 38–273 and Next teammate 281–471; bag window headers with the grip at 344–549 and Close bag at 557–680 (Bag_58). The four bow captures and `inventory-equipped-4` and `nearby-outline-0-8` have all 11 world actors built and visible. In `f98b9107` the bow session built the layer from frame 387 to frame 397 (295 ms), and `combat-ready-14` is frame 398. In `44c26c6b` all 38 solo and LAN captures have every world actor and corpse built and visible; the player arrow exists only in frame 406 and the bowman arrow in frames 481–482.

Image identities of the final run (relative to `.local/runs/game-tests/44c26c6b-2059-42a3-848e-36390b1a8df6/`):

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-inventory-nested-5.png` | 95646 | `d6f69b3a9fba08f299628d5f4372023679ba5975a5e111df578c9c674a32e923` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-stash-first-10.png` | 106581 | `e581fb1a111c736d7b09bb6513af74e4312c0ef214cd7ea21ea3d6c90b4f411e` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-stash-withdrawal-12.png` | 108262 | `a47dacf0526a31060b964f360d5611de5c12b937510317e8ffb916c82fbd10c2` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-combat-ready-14.png` | 51189 | `a62b70ad26f02db21719f71e136cdef8594e0f8c2955da03d9386924bc7e6c3d` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-combat-fired-15.png` | 51108 | `cc67b51f00412ee637de0a94e21b9e3de243cc69519b22d6a0245d8e8af6b525` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-combat-empty-16.png` | 50672 | `e443a946d6c69de8347891701cad6091da4d1a435ae5ed3ba09ffb05560f10cc` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-combat-broken-defense-17.png` | 51305 | `9a81e83622d53dca22922872cb305275f569daaff9b0ea5818fa6a5bd129d55b` |
| `4989fd1d-697c-425c-965c-f82e4436ac47/solo/draw-life-ready-19.png` | 27326 | `6609280df1acda737424fcd7771384fdf5030660dbe78f5f8355efc20423eea1` |
| `ae85d03b-6dd4-4570-aa6b-069a7a011965/host/draw-conflict-original-host-2.png` | 117066 | `ce2a10ef5800de5f0e6b29cf6dd7c4c9158cb4700f56c8bdc7e3028d146d7b7f` |
| `ae85d03b-6dd4-4570-aa6b-069a7a011965/host/draw-succession-next-5.png` | 43457 | `81baf4c4d7fd3aadb5b9d12ea31acdf1e925a2497ca35f4dcea5f187bbcfe31c` |

Agent image inspection (findings, not judgments). The agent opened the stash, nested-bag, bow and spectator captures of `f98b9107`, and `draw-stash-first-10`, `draw-combat-ready-14` and LAN `draw-succession-next-5` of `44c26c6b`, at 1280×720. It also opened 4× nearest-neighbour crops of the survivor region of the four bow captures of `cb25e265`. `inventory-nested-5`, `stash-first-10`, `stash-withdrawal-12`, `combat-ready-14` and `conflict-original-host-2` are byte-identical between `f98b9107` and `44c26c6b`.

- `draw-stash-first-10` and `-withdrawal-12`, and LAN `draw-conflict-original-host-2`: the pager row shows Previous, the page field "1", "of 2", Go to page and Next whole and apart, under the nearby target button. Close inventory sits inside the panel border and no longer touches the target button.
- `draw-life-ready-19` and LAN `draw-succession-next-5`: "Previous teammate" and "Next teammate" are fully visible side by side; the card is wider (24–487) and in LAN shows "Following P2 · Guest 1" with the highlighted "P2 · Guest 1" row under them.
- `draw-inventory-nested-5`: the bag window header shows "Small backpack" and "Close bag" apart, inside the window, and the caption "Carried / Small backpack · Depth 1" fits on one line.
- `draw-combat-ready-14`, `-fired-15`, `-empty-16`, `-broken-defense-17`: the controlled survivor is the authored body (no yellow rectangle), the two melee hostiles stand on it, and the hostile bowman is drawn right of the camp, aiming its bow in `-broken-defense-17`. At this scale the bow in the survivor's hands is mostly hidden behind the melee hostiles. No arrow is in flight in any capture, for the reason in cause 4.

### No-window gate

All no-window work ran on clean trees. The only expected non-passes are `asset-pipeline.runner.prelaunch-source` and the eight deferred Phase 4 recipe cases, and the selector picked none of them for these changes.

| Check | Revision | Result |
| --- | --- | --- |
| `node --test` on `phase06-drivers.test.cjs`, `tools/game-tests/*.test.cjs` and `tools/lan-checks/*.test.cjs` | `8406518` | 194 of 194 passed (185 before this plan plus the nine new subtests) |
| Selector (`.local/temp/06-25-rr-select.cjs`, phase-end 6, base `d4d26c0e40774bf5abe6de0c6e6046b9d9329e7d`) | `f9adc4f` | 31 tier 1–2 cases marked "declared input changed" or "affected by": `verification.rules`, `.engine`, `.runner` and `.register`, the seven `gameplay-checks` core and runner cases, and the twenty `lan-checks` core, network, adapter and runner cases. The tier 3 cases it marks affected are the `gameplay-checks.rendered` and `lan-checks.rendered` cases (foundation tag). They are left to the focused rerun |
| `528d2286-fc88-4b28-b929-b8277e1d62be`: `basic.strict-build`, `basic.repository`, `basic.pure`, the 31 selected cases and the six `phase06.headless` cases (40) | `f1c4a1c` | 35 passed and 5 failed: `basic.repository`, `gameplay-checks.core.permissions`, `lan-checks.core.permissions`, `verification.rules` (443 of 451) and `verification.engine` (21 of 22). All five failed on the missing engine access permits fixed in `7dd67b9` |
| `84ed13d9-2e59-4c1e-bd69-e801a7d1be6f`: the five failures plus `basic.strict-build` and `basic.pure` | `5aa0ef1` | 6 of 7 passed. `lan-checks.core.permissions` failed on its pinned production method list, fixed in `66d01ce` |
| `5308ebbd-e298-49ef-9aea-b91f6bb3e9a2`: the same seven | `8406518` | 7 of 7 passed (`verification.rules` 451 of 451, `verification.engine` 22 of 22) |
| `asset-bindings --check`, `current-replay --check` and `ac08-bindings --check` | `8406518` | All pass (ac-08 repositorySha256 `0b89be9925775bc31c3f4e5858d9b285cc491b28864e1056fce2f611dba0bba8`) |
| `node src/godot-game/tools/game-tests/edge-check.cjs 6` | `8406518` | 132 expected, 132 methods |

### Gap closure 06-26 outcome

The stash pager, the spectator follow row, Close inventory and the bag window headers now draw every control whole, apart from the others and inside its panel. The bow seed shows the authored survivor and the hostile bowman, because every rendered phase06 picture now waits for the built appearance layer. The settled-view gate rejects clipped or covered text, overlapping interactive siblings, controls that leave their panel and unbuilt appearances, with tests built from the Run 3 records. D-50 records that Phase 10 carries the four release-acceptance procedures.

These runs are diagnostic and give no Phase 6 credit. A fresh review, the focused rerun (which includes the selector-affected `gameplay-checks.rendered` and `lan-checks.rendered` cases) and the 06-26 summary follow. The creator's image judgments in 06-VERIFICATION stay pending.

## Post-review focused rerun (2026-11-30)

This run follows the gap closure 06-26, its review fixes GC-01 to GC-05 and their clean re-review. It ran once on the reviewed revision, with no source repair before or after it. Run 1 to Run 3 and the gap closure section above are unchanged.

| Field | Value |
| --- | --- |
| Invocation | `85473c2c-f82a-4728-9f1b-12830b342827` |
| Tested revision | `71fe736dd4a25a00d464c5a69673648d7887777f` (`clean` true, `sourceChanged` false) |
| Review record | `.local/temp/phase06-review.json`: revision `71fe736dd4a25a00d464c5a69673648d7887777f`, reviewed source `dafef1bc1234ed027545191c9c4336d1e3c9d0e4`, reviewer "gsd-code-reviewer (fresh and independent; gap closure 06-26 re-review 2cf9959); GR-01 (P3) accepted by the orchestrator in 71fe736; commits after dafef1b are review records only", status `clean`, reviewed range `d4d26c0..dafef1bc1234ed027545191c9c4336d1e3c9d0e4` |
| Comparison base | `origin/dev` at `b9aaa2b951e6f5dc128a17c7d58e0d17ffe10cb6` (merge base, unchanged since Run 1), 250 changed paths |
| Command | `node src/godot-game/tools/game-tests/check.cjs --phase-end --phase 6 --review .local/temp/phase06-review.json` |
| Environment | Windows 10 Enterprise LTSC 2021 x64 (10.0.19044), Node 24.22.1, Godot 4.7.2 Mono, the development desktop (one 3840×2160 physical monitor), each game client at 1280×720. PowerShell 7 (`pwsh`) was on PATH for the run only. A read-only watcher logged every foreground change. No user window was closed and no process was killed |
| Window minimize | Immediately before the invocation every `claude.exe` main window was minimized with user32 `ShowWindow(h, 6)` and checked with `IsIconic`: `2026-11-30T10:10:54.018Z claude.exe pid=32484 hwnd=58984652 IsIconic before=True after=True`, foreground then `explorer` `Progman` |
| Foreground during rendered work | Only owned Godot clients, the drivers' owned focus windows ("Owned LAN focus observation", "Owned foundation focus check"), the desktop (`Progman`) and Idle held the foreground while a game window was open: solo and phase06 LAN 10:12:19–10:13:01, `gameplay-checks.rendered` 10:32:17–10:36:00, `lan-checks.rendered` 10:43:11–10:44:39, inspection 12:35:22–13:04:54, hub 13:05:32–13:07:18. The Claude window and the taskbar took the foreground at 12:06:22 (only no-window asset-pipeline work running) and at 13:41:17, 14:17:11 and 14:43:20 (only no-window verification groups running) |
| Timing | Started `2026-11-30T10:10:58.401Z`, finished `2026-11-30T14:52:50.567Z` (16912.166 s) |
| Runner status | `fail`, exit 1: 155 passed, 9 failed, 0 blocked of 164, with P1–P4 pending review |
| Disposition | 155 passed. The 9 failures are exactly the nine specifically blocked rows of Run 3 (repair round 3 scope decisions 1 and 2), with the same causes. No other row failed or was blocked |
| Disk | D: had 50377 MiB free at the start and 34768 MiB at the lowest point. A background sweeper deleted idle `.local/temp/build-*` folders (254 deletions, 20-minute idle threshold) and the remaining 58 were deleted after the run. No `.local/runs` report was pruned. 37928 MiB was free afterwards |

### Selection and scope decision

The catalog selector (`select()` in phase-end mode for phase 6, read-only) against base `aa5682ba2f5da8c4738ec1ca3c05d9b82d5cbf04`, the revision of Run 3, sees 24 changed paths and selects 88 checks: Critical smoke 2 (`gameplay-checks.rendered.tracer`, `lan-checks.rendered.walkers`), phase baseline 38 (the six solo, three LAN, six headless, packaged, `basic.*` and 18 `phase06.inspection` cases), declared input changed 5 (`verification.rules`, `.engine`, `.runner`, `.register`, `gameplay-checks.core.permissions`) and affected 43 (the other `gameplay-checks` core and runner cases, the nine other `gameplay-checks.rendered` cases, the twenty `lan-checks` core, network, adapter and runner cases and the nine other `lan-checks.rendered` cases, all through the foundation tag).

[Local testing](../../../docs/workflow/local-testing.md) step 7 decides the scope: after repairs, the entire selected scenario set is rerun on the repaired build, and "combining earlier passes with focused repair results alone does not replace it". The 2026-11-23 amendment limits only the per-plan rerun (step 1). The gap closure repaired defects found in the Run 3 images, so the final selected-set pass had to be repeated. The phase-end selection against `origin/dev` selects the same 164 checks as Run 3 and contains all 88 affected checks; the other 76 are `verification.graph`, `.pins`, `.docs` and `.state`, 71 `asset-pipeline` headless cases (including the nine scoped-out rows) and `asset-pipeline.rendered.hub-navigation`. One invocation of the full selected set therefore ran the affected (focused) checks and the final selected-set pass on one revision, without a duplicate launch.

The 158 omitted rows are the same as in Run 3 and receive no credit: Phase 11 37 (every D-49 case, including `lan-checks.rendered.admission`, the two-player `lan-checks.rendered.timing` and the eleven `.four-player` variants), Phase 10 5, Phase 9 44, Phase 8 25, Phase 7 18, Phase 5 25 and Phase 6 4 (`A-05`, `A-22`, `A-23`, `A-27`, carried by Phase 10 under D-50). **No case in this run measures the 250 ms limit of 03-SPEC AC-07.**

### Groups

| Group | Pass | Fail | Blocked | Reported launches | Wall time |
| --- | ---: | ---: | ---: | ---: | ---: |
| basic | 4 | 0 | 0 | 1 | 74.487 s |
| phase06.solo | 6 | 0 | 0 | 1 | 29.136 s |
| phase06.lan | 3 | 0 | 0 | 2 | 27.682 s |
| phase06.headless | 6 | 0 | 0 | 5 | 32.005 s |
| phase06.packaged | 1 | 0 | 0 | 6 | 76.706 s |
| gameplay-checks.headless | 7 | 0 | 0 | 0 | 1031.148 s |
| gameplay-checks.rendered | 9 | 0 | 0 | 1 | 236.510 s |
| lan-checks.headless | 20 | 0 | 0 | 17 | 417.372 s |
| lan-checks.rendered | 10 | 0 | 0 | 6 | 97.794 s |
| asset-pipeline.headless | 62 | 9 | 0 | 10 | 6614.128 s |
| phase06.inspection | 18 | 0 | 0 | 1 | 1808.907 s |
| asset-pipeline.rendered | 1 | 0 | 0 | 1 | 144.855 s |
| verification.rules | 1 (451 of 451 nested) | 0 | 0 | 0 | 4109.795 s |
| verification.graph | 1 (27 of 27 nested) | 0 | 0 | 0 | 859.237 s |
| verification.engine | 1 (22 of 22 nested) | 0 | 0 | 0 | 930.685 s |
| verification.runner, pins, register, docs, state | 5 (36, 27, 46, 36 and 33 nested, all passed) | 0 | 0 | 0 | 69.666 / 101.385 / 78.785 / 65.170 / 106.317 s |

`phase06.lan` launched a host and one guest (D-49). `phase06.inspection` ran 1808.907 s within its 2660 s driver budget. Cases run by an inherited suite report `durationMs` 0; their time is in the group wall time.

### Case outcomes

Passed (155):

- **basic (4):** `basic.strict-build`, `basic.repository` (34.849 s), `basic.pure` (7.091 s), `basic.headless` (11.685 s).
- **phase06.solo (6):** `world` (1.233 s), `movement` (2.456 s), `inventory` (1.534 s), `stash` (2.181 s), `combat` (1.993 s), `life` (3.170 s).
- **phase06.lan (3), host and one guest:** `population` (2.412 s), `conflicts` (2.532 s), `succession` (4.845 s).
- **phase06.headless (6):** `world` (1.716 s), `start` (1.633 s), `inventory` (0.804 s), `combat` (1.480 s), `lifecycle` (1.293 s), `lan-privacy` (12.723 s, host and three guests).
- **phase06.packaged (1):** 72.135 s.
- **gameplay-checks (16):** `core.authority`, `core.input`, `core.lifecycle`, `core.permissions`, `runner.integrity`, `runner.processes`, `runner.repeatability`; rendered `tracer` (Critical, 5.143 s), `menu` (21.461 s), `directions` (30.110 s), `distance` (29.988 s), `world` (96.394 s), `lifecycle` (16.207 s), `focus` (10.517 s), `quit` (7.758 s), `resources` (5.145 s).
- **lan-checks (30):** the 20 core, network, adapter and runner cases, and rendered `entry`, `browser`, `join-errors`, `profiles`, `moving-join`, `walkers` (Critical, walking in turns), `focus`, `guest-lifecycle`, `host-end`, `host-loss`.
- **asset-pipeline headless (62):** every selected case except the nine below, including `content.native-permissions` (3960.150 s), `content.census` (270.973 s), `hub.source` (498.808 s), `hub.lifecycle` (491.330 s), `export.hub-consumer` (46.692 s) and `export.portability` (101.503 s).
- **phase06.inspection (18):** `heldout.H14` (227.730 s), `H16` (204.514 s), `H17` (163.154 s), `H18` (335.383 s); `UIH.CHARACTER-PREVIEW.empty` (54.019 s), `.loading` (43.578 s), `.error` (64.469 s), `.partial` (64.399 s), `.overflow` (44.876 s), `.long-text` (44.880 s); `UIH.UI-COLLECTIONS.empty` (52.944 s), `.loading` (58.304 s), `.error` (58.910 s), `.populated` (50.519 s), `.partial` (59.925 s), `.overflow` (98.711 s), `.zero-one-many` (82.971 s), `.long-text` (62.241 s).
- **asset-pipeline.rendered (1):** `rendered.hub-navigation`, with P1–P4 pending review.
- **verification (8):** `rules`, `graph`, `engine`, `runner`, `pins`, `register`, `docs`, `state`.

Specifically blocked rows (9), recorded with their original results and not credited, each failing in 1–2 s with the cause named in Run 3: `asset-pipeline.runner.prelaunch-source` (`unrelated-passing-case`, expected-blocked under D-46), `asset-pipeline.audio.feasibility` and `media.conversion` (`CAPTURED_ROOT_REQUIRED`), `media.scale`, `bodies.b-wide`, `bodies.complete-fit` and `buildings.defense-state` (`CHILD_FAILED common.bow …`), `export.profile` (`RESOURCE_MISSING … 04-02-entry-93386745/manifest.json`) and `export.layout` (`EXPORT_SOURCE_CASE …/.NETCoreApp,Version=v10.0.AssemblyAttributes.cs`).

### Image identities

All 173 captures, 158 in the invocation and 15 in the hub run, are decoded 1280×720 PNG files (checked from each IHDR). Sub-run folders, relative to `.local/runs/game-tests/85473c2c-f82a-4728-9f1b-12830b342827/`: solo `a00789ac-07ec-472b-b781-5ac757d9d7e7/solo/` (23), phase06 LAN `b233dc3e-0049-4198-9f23-a41a9d3b9dfc/host/` (10) and `guest-1/` (5), inspection `b03a9f07-1781-492c-88f1-5836760d3394/inspection/` (88) and inherited lan-checks `80d65ea2-355d-4853-888a-1ac6b686073b/` (`G2/` 19, `G3/` 13). The phase06 headless group is `5ed18e22-daf1-43d2-891c-6dd143527ebb` and the package group `5e455f5b-9cb6-43bd-98c4-f2197ca376b8`. The hub captures are in `.local/runs/asset-pipeline/e98b4030-faa7-4b4f-acfb-f9db1f998376/hub/`. Each case's record lists its captures with hashes.

| Image | Bytes | SHA-256 |
| --- | ---: | --- |
| `a00789ac-…/solo/draw-inventory-equipped-4.png` | 81361 | `f543632b982d557ea5bba2a04a82a9fd41f540f60433694d16e5f5edf91a1d3e` |
| `a00789ac-…/solo/draw-inventory-nested-5.png` | 95646 | `d6f69b3a9fba08f299628d5f4372023679ba5975a5e111df578c9c674a32e923` |
| `a00789ac-…/solo/draw-stash-first-10.png` | 106581 | `e581fb1a111c736d7b09bb6513af74e4312c0ef214cd7ea21ea3d6c90b4f411e` |
| `a00789ac-…/solo/draw-stash-withdrawal-12.png` | 108262 | `a47dacf0526a31060b964f360d5611de5c12b937510317e8ffb916c82fbd10c2` |
| `a00789ac-…/solo/draw-combat-ready-14.png` | 51189 | `a62b70ad26f02db21719f71e136cdef8594e0f8c2955da03d9386924bc7e6c3d` |
| `a00789ac-…/solo/draw-combat-fired-15.png` | 51106 | `46ee596dd8066dcd5158dd919b7faf5c94e7b72ea60abab397adb3f700c2c763` |
| `a00789ac-…/solo/draw-combat-empty-16.png` | 50648 | `032d97e92f976e759c3718522cbb9ad68a1b69c9f6399d1fe96cf9a7cda0e039` |
| `a00789ac-…/solo/draw-combat-broken-defense-17.png` | 51303 | `d659e38eb5af4602b3b406ec47320ceab3c75d73465b2d4b066e5a850e18769a` |
| `a00789ac-…/solo/draw-life-ready-19.png` | 27481 | `96b71bbeb0bb7161644d7b6e72654c9bdbc0c7139135ac16b14063eaa1265524` |
| `a00789ac-…/solo/draw-life-transfer-20.png` | 54693 | `67ee85a0ace0f5fa07b1e7a8d76331d0045202846a37ab09f91872ca32a67cb6` |
| `a00789ac-…/solo/draw-life-cleanup-21.png` | 54693 | `67ee85a0ace0f5fa07b1e7a8d76331d0045202846a37ab09f91872ca32a67cb6` |
| `b233dc3e-…/host/draw-conflict-original-host-2.png` | 117066 | `ce2a10ef5800de5f0e6b29cf6dd7c4c9158cb4700f56c8bdc7e3028d146d7b7f` |
| `b233dc3e-…/host/draw-conflict-current-host-3.png` | 119604 | `41837440babb2ddc8827b309e16b7a7644cec6ef537fcea948a07df013eef259` |
| `b233dc3e-…/host/draw-succession-next-5.png` | 43402 | `4b422683dd39cc8d165331f931fdac524721f679d27d2fd12868cfb80884151a` |
| `b233dc3e-…/guest-1/draw-conflict-original-guest-1-2.png` | 113083 | `700fbc38eca71b59ec71183dcbac77caddf8ea00a56e9ebcbd5d1085b8ac2ba1` |
| hub P1 `rendered.hub-smoke-source-details.png` | 145503 | `755e8d5be91a2d8784e572fc4145a0f534c3343637dae5ebe0dbc56158d39548` |
| hub P2 `rendered.hub-smoke-category-0.png` | 130477 | `9e0936f6ec0094bdc76532ae1ef05a7b4b9a64bc858fb2623419851f336138ef` |
| hub P4 `rendered.hub-smoke-death-step.png` | 79662 | `0055bce85f4681d0f2729de6712baefae0262c8ac8c0a4e4ce4879f3e03d39e9` |

`inventory-nested-5`, `stash-first-10`, `stash-withdrawal-12`, `combat-ready-14` and `conflict-original-host-2` are byte-identical to the final diagnostic run `44c26c6b`. `life-ready-19` and `succession-next-5` differ from it, as expected after GC-01.

### Agent image inspection (findings, not judgments)

The executor (an AI agent) opened `draw-stash-first-10`, `draw-inventory-nested-5`, `draw-combat-ready-14`, `draw-combat-broken-defense-17` and `draw-life-ready-19` (solo), `draw-succession-next-5` and `draw-conflict-current-host-3` (host), `draw-conflict-original-guest-1-2` (guest), the inspection capture `CHARACTER-PREVIEW.error-failed-character` and hub P1 `source-details` at 1280×720, and read the matching control records (`bounds` field included). These are observations. They do not pass or fail a case, and they are not the creator's judgments.

- **Pager row** (`stash-first-10`, host `conflict-current-host-3`, guest `conflict-original-guest-1-2`): Previous 824–918, page field "1" 926–988, "of 2", Go to page 1031–1146 and Next 1180–1238, all at y 202–242, whole and apart, below the stash target button and inside the panel (bounds 24–1256 × 112–640). Close inventory is at 1078–1248 × 116–156, inside the panel border and clear of the target button. None of the 121 visible controls of `stash-first-10` is `clipped`. The "100" coin quantity labels still start on the left edge of their icons (Run 3 finding, unchanged).
- **Spectator card** (`life-ready-19` solo, `succession-next-5` host): the card is 24–487 × 342–696, fully inside the 1280×720 screen. Respawn 38–214, Previous teammate 38–273 and Next teammate 281–471 (y 450–492) are whole and inside the card, and each records the card as its `bounds`. In LAN, "Following P2 · Guest 1" and the highlighted "P2 · Guest 1" row (38–471 × 554–596) sit under them inside the card. Solo shows "No living teammates to follow" with both teammate buttons disabled. The lower third of the card is empty.
- **Bow seed** (`combat-ready-14` to `-broken-defense-17`): the controlled survivor is the authored body with the "P1 · You" tag, the two melee hostiles stand on it, and the hostile bowman is drawn right of the camp, aiming in `-broken-defense-17`. No placeholder rectangle. The HUD shows the bow in the left hand and Ready arrows 1, then 0. No arrow is in flight in any capture (gap closure cause 4).
- **Close inventory and bag headers** (`inventory-nested-5`): Close inventory is inside the panel. The Small backpack window header (grip 344–549, Close bag 557–680, window 336–688) is whole. The hovered item tooltip ("Small pouch · Weight 0.15 kg · Storage 2 × 2", about 390–690 × 297–376) covers the nested Small pouch window header (grip 396–601, Close bag 609–732, window 388–740), so only "bag" of its Close bag shows. The tooltip is a popup and is outside the settled-view rule. The image is byte-identical to `44c26c6b`. The two bag caption labels ("Carried / Small backpack · Depth 1", "Carried / Small pouch · Depth 2") record rects 691 and 619 px tall (to y 957 and 961, past the window and the screen) while their text draws on one line at the top. They are not interactive, so the panel and screen rule does not apply to them. The `44c26c6b` records show the same.
- **Still present from Run 3:** `draw-life-transfer-20` and `draw-life-cleanup-21` are byte-identical again. The inspection and hub captures still carry the third-party performance overlay and the "ù" title separator, and hub P1 still cuts the body at the waist when details are shown.

### Pending judgments

P1–P4 for `asset-pipeline.rendered.hub-navigation` and the creator's judgments recorded as pending in 06-VERIFICATION stay pending. They receive no credit until the creator records them, citing this invocation, checkpoint and image.

### Post-review focused rerun outcome

On the reviewed revision `71fe736`, the full selected set passed 155 of 164 with 0 blocked. Both Critical smoke cases, all six solo, all three LAN (host and one guest under D-49), all six headless, the Release package, all 18 handoff inspections and every affected `gameplay-checks.rendered` and `lan-checks.rendered` case passed. The 9 failures are the rows scoped out before Run 3. No source was repaired after the run.

Fresh phase-end run recorded on `71fe736dd4a25a00d464c5a69673648d7887777f`: invocation `85473c2c-f82a-4728-9f1b-12830b342827`, 155 passed, 9 specifically blocked, 0 other failures.
