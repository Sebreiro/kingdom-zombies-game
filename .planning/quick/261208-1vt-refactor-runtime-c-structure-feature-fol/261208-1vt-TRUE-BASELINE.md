# True pre-refactor baseline vs current branch (quick 261208-1vt)

Baseline: 13a969f0 (merge base with dev), worktree kz-baseline-13a969f0. Current: 1d43c33d at run time, 8e3e4d30 after two small fixes. All through the repo runner (check.cjs) and the node control tests; no raw whole-project dotnet test.

## Counts per case (5 runner runs, 127 case rows)

- SAME_PASS: 116
- SAME_FAIL_ENV: 9
- REGRESSION: 1
- FIXED: 1
(after the two in-branch fixes; before them the table had 3 REGRESSION and 1 FIXED, see below)

## Runs

| run | baseline | current |
|---|---|---|
| pr | pass 121.1s 9638c497-4794-492a-b21a-157823cc5933 | pass 103.3s ec085ea6-2a93-42bd-a4b9-985ec28607bb |
| tier1 | pass 75.5s 7e0e0ada-0478-4ac9-9e3a-3bccf6691195 | pass 68.2s c80e904a-63b3-4cea-b765-3f75ec739f3c |
| phase06 | pass 71.9s 1e0eb868-82a0-49bf-9510-6556397a18b4 | pass 76.9s 5249ff4e-f106-41d4-a939-9d609d202320 |
| phase07 | pass 489.8s de30061b-51e1-4507-b270-9bf3b4c04f67 | pass 477.0s 54fe4d7a-3a02-4a09-a2bc-99984083fe3f |
| tier2 | fail 10827.3s 5bf9472a-93e1-473c-a8ab-b2d387518497 | fail 2755.6s 8f8b0a9a-6c9c-47cc-8db9-13305bc2820b |

Baseline tier 2: 91/101 pass, 10 fail. Current tier 2 (first pass): 89/101, 12 fail; after the fixes 91/101 pass on the same cases, 10 fail, and the remaining failures differ from the baseline in two cases only (native-permissions fails now, verification.engine passes now).

## Node control batches

| batch | baseline | current |
|---|---|---|
| batchA | 545/545 pass, 9.8s | 539/539 pass, 8.2s |
| batchB | 88/88 pass, 38.2s | 89/89 pass, 37.8s |
| batchC | 90/90 pass, 90.3s | 90/90 pass, 92.8s |
| batchD | 1/1 pass, 0.1s | 1/1 pass, 0.1s |

## Test counts

- tier 1 pure xunit tests: 820 -> 802
- pr basic.pure: baseline 820, current 802; basic.repository 4 -> 2
- node control tests: 724 -> 719
- native permissions case: 252 launches (Check_PresenterNative) -> 107 selected (whole class)
- verification.engine obligations: 22 -> 13 (9 engine obligations removed by stage S)

## Not SAME_PASS (per case)

| class | run | case | baseline | current | duration base/cur |
|---|---|---|---|---|---|
| REGRESSION | tier2 | asset-pipeline.content.native-permissions | pass  | fail CHILD_FAILED | 5876.5s / 165.3s |
| FIXED | tier2 | verification.engine | fail  | pass  | 0.0s / 0.0s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.audio.feasibility | fail CAPTURED_ROOT_REQUIRED | fail CAPTURED_ROOT_REQUIRED | 1.8s / 1.7s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.bodies.b-wide | fail CHILD_FAILED | fail CHILD_FAILED | 1.5s / 1.9s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.bodies.complete-fit | fail CHILD_FAILED | fail CHILD_FAILED | 1.6s / 1.9s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.buildings.defense-state | fail CHILD_FAILED | fail CHILD_FAILED | 1.4s / 1.9s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.export.layout | fail EXPORT_SOURCE_CASE | fail EXPORT_SOURCE_CASE | 1.5s / 1.8s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.export.profile | fail RESOURCE_MISSING | fail RESOURCE_MISSING | 1.3s / 1.8s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.media.conversion | fail CAPTURED_ROOT_REQUIRED | fail CAPTURED_ROOT_REQUIRED | 1.5s / 1.7s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.media.scale | fail CHILD_FAILED | fail CHILD_FAILED | 1.7s / 1.8s |
| SAME_FAIL_ENV | tier2 | asset-pipeline.runner.prelaunch-source | fail  | fail  | 2.3s / 3.1s |

In the table above phase06.packaged and text.compatibility are counted as SAME_PASS because they were repaired; their first-pass current result was fail (CHILD_FAILED managed-publish, TEXT_OWNED_AUDIO_RETIREMENT).

## Regressions traced

- FIXED IN BRANCH phase06.packaged (49aa8865): ExportRelease publish failed IDE0005: usings of FoundationFixtureEntry.cs and FoundationMenu.cs are used only under #if DEBUG after the namespace move. Proof: D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development/.local/runs/game-tests/c29bd17f-a9aa-4c5f-99a3-2a526985c19a/summary.json
- FIXED IN BRANCH asset-pipeline.text.compatibility (8e3e4d30): text-data.cjs harness reflected on AudioPreview._audio._players and BuildingPreview._completedTier/_requestedTier/_progress which moved to AudioState.Players and BuildingState properties. Proof: D:/GitWorktrees/KingdomZombies/kz-07-camp-economy-and-development/.local/runs/game-tests/c29bd17f-a9aa-4c5f-99a3-2a526985c19a/summary.json
- OPEN asset-pipeline.content.native-permissions: refactor commit 378d83d0 changed the selection from the 252-case Check_PresenterNative theory to the whole ContentNativePermissionTests class; 89 of its 107 tests read .local/temp/asset-pipeline/04-23-current-model/normalized-index.json and sibling retained artifacts that exist in no checkout; the same 89 fail when the baseline class is run the same way (np-base: 123 tests, 89 failed, DirectoryNotFoundException). Needs a creator decision.

## SAME_FAIL (identical at baseline and current)

- asset-pipeline.export.layout EXPORT_SOURCE_CASE
- asset-pipeline.audio.feasibility, asset-pipeline.media.conversion CAPTURED_ROOT_REQUIRED (pinned extract scripts want outputs under .phase4)
- asset-pipeline.media.scale, bodies.b-wide, bodies.complete-fit, buildings.defense-state CHILD_FAILED (portable-scale, body-source-b, defenses-guard-source)
- asset-pipeline.export.profile RESOURCE_MISSING .local/temp/asset-pipeline/checkpoints/04-02-entry-93386745/manifest.json
- asset-pipeline.runner.prelaunch-source assertion unrelated-passing-case (identical message)

## Hand-over facts

- Leftovers of the paused run: pr, tier1 and phase06 reports at baseline were complete, clean, on 13a969f0 and were reused; phase07/tier2 had exit 127 (incomplete) and batchB had two failures caused by tier2 having emptied game/.godot/mono/temp/bin/Debug; all rerun.
- Stray processes at start: node --test batchC (pid 15732, started by the paused chain.sh, finished by itself 23:56) and four idle MSBuild node-reuse dotnet.exe (pids 11448, 15232, 6432, 12728) that exited on their own; nothing killed
- verification.engine at baseline fails (engine.generated-boundary CHILD_TIMEOUT) in both tier2 and a separate rerun (36786130); current passes 13/13 because stage S removed the generated-boundary obligation and eight others.

## Files

- Baseline run folders were deleted with the baseline worktree; the baseline summary.json files are kept in tb2/base-reports/, node logs in tb2/base-batch*.log, the per-case table in tb2/cmp.json and true-baseline.json.
- Current reports stay under .local/runs of this worktree (tier2 first pass 8f8b0a9a-6c9c-47cc-8db9-13305bc2820b, repaired cases c29bd17f-a9aa-4c5f-99a3-2a526985c19a, final pr 5eb2f4f3-3ad8-4db2-9a1f-b572f7b1f596).
