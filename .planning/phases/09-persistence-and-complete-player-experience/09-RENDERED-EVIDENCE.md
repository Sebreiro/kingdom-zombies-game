# Phase 9 rendered and phase-end evidence

This page holds the window runs and the full pass of phase 9 on the Windows development PC. There is no virtual machine. Every game window has 1280x720, except in the row `persistence.solo.surfaces-large` (1920x1080, U-130). The page only grows: each run stands here as it happened, and a failed run stays in the record.

## Current status

**Each of the 278 rows of the phase has a pass as its newest result. The full pass itself failed: it was 276 of 278.** It ran once. The red rows were `campaign.solo.rally` and `verification.runner`. Both causes lay in the tests, both are repaired (`4567a5c4`, `73d61a53`), and both rows have passed since.

**Not all passes are on the last commit.** After the repairs of the two checks 89 rows ran again and all passed: 27 without a window on `d690a233`, 60 with a window on `22d2e1cb` and two on `f27fb408`. The other 189 keep an older pass. For most of them it **holds only by content**: by its paths the catalog names them for a later change, and this page gives the reason why the change cannot reach them. See "Is there a pass for each row?".

**The fault of the game that was found with the first red row is repaired too** (U-184 to U-187). See "The rows of the list of targets" and "The wheel". One independent reader read all of it in round 10 of [09-REVIEW](09-REVIEW.md). That look is clean on `f805504b`.

**The game changed after `f805504b`.** A security check and a UI check found faults, and their repairs are in `e5597842`, `fbeb3275`, `44854b55` and `1486e377`. The fifth look of the same reader found one more, R10-08, which is repaired in `8aca2186`, with two smaller things in `2c13ef07` and `921b1f67`. The sixth look read these too and is clean on `d690a233`. So 89 rows ran again, and all of them passed. See "Repairs after the two checks".

**The game changed once more after these runs.** The new pictures showed wrong text sizes, a wrong text colour and a label in the wrong place. The repairs are in `ac5a8940`, `b8a1d9ec` and `0af2d4f3`. The full run of `basic.pure` then found that the release build failed, and `fc3b7962` repairs that (U-211). The eighth look of the reader is clean on `fc3b7962`. 11 rows ran again on `ce14a4a4`, 5 of them with a window, and all passed. See "Repairs after the new pictures".

**The hosted checks were red from 2026-12-29 on, and the game changed again for it.** The run noticed it only after the verification. One cause was a fault of the game on Linux. All causes are repaired on `f584a90b`, and 15 rows ran again and passed on this PC. Only the next hosted run can show that Linux is green. See "Hosted checks".

**Since then the hosted checks are green on Windows and Linux**, and the seven rows of saving and loading with a window passed again on `12a91637`. See "Hosted checks".

**What is still open:** both checks of the creator, the ear for the sounds, and everything under "Not proven". An agent judged all pictures. No person has looked at them.

The declaration below was committed before the first window.

## Declaration

Written and committed on 2027-01-01 before the first window run.

| Point | Value |
| --- | --- |
| Reviewed commit | `e1f75d0ba30ece64eb56e4766e97718bb33ff9e7`, clean in round 8 of [09-REVIEW](09-REVIEW.md). Since the repairs it is `c9f8dd673c4ab7878a707df19c8a1871332b3d58`, clean in round 9. Since the repairs after the full pass it was `f805504b6fbdad1595a6cabf93f7e20241c3eb23`, clean in the fourth look of round 10. Since the repairs after the two checks it is `d690a233b052259e56834fc78be6f843f822b278`, clean in the sixth look. Since the last repairs it is `fc3b7962992a2f5e2628765427c28e5a46910c3b`, clean in the eighth look |
| Tested commit | The one that each run names. Since the reviewed commit only `.planning/` changed, as long as "Repairs" is empty |
| Base | `origin/dev` at `eedd6bc716171697a91dbb4d6bccc044840394bf`, fetched on 2027-01-01. It is also the merge base |
| Changed files outside `.planning/` | 786, and 861 with it. On `f805504b` they are 792 and 868, on `d690a233` 797 and 876, and on `fc3b7962` 798 and 877 |
| Selection | `select` of the [catalog](../../../src/godot-game/tools/game-tests/catalog.cjs) with `phase-end`, phase 9 and all files that differ from the base. Printed without running it |

### Selected rows

278 rows: 27 of tier 1, 126 of tier 2, 125 of tier 3. Only the rows of tier 3 need a window.

| Group | Rows | Tier |
| --- | --- | --- |
| `survivors.solo` | 7 | 3 |
| `survivors.lan` | 3 | 3 |
| `survivors.headless` | 12 | 2 |
| `basic.pr` | 4 | 1, 2 |
| `survivors.packaged` | 1 | 2 |
| `camp.headless` | 23 | 2 |
| `campaign.headless` | 18 | 2 |
| `campaign.solo` | 7 | 3 |
| `campaign.lan` | 3 | 3 |
| `camp.solo` | 10 | 3 |
| `camp.lan` | 4 | 3 |
| `persistence.headless` | 11 | 2 |
| `persistence.solo` | 4 | 3 |
| `persistence.lan` | 3 | 3 |
| `verification.rules` | 1 | 1 |
| `verification.engine` | 1 | 2 |
| `verification.runner` | 1 | 1 |
| `verification.pins` | 1 | 1 |
| `verification.docs` | 1 | 1 |
| `verification.state` | 1 | 1 |
| `gameplay-checks.core` | 3 | 1 |
| `gameplay-checks.rendered` | 9 | 3 |
| `gameplay-checks.runner` | 3 | 1 |
| `lan-checks.core` | 6 | 1 |
| `lan-checks.network` | 5 | 2 |
| `lan-checks.adapters` | 3 | 1 |
| `lan-checks.runner` | 5 | 1, 2 |
| `lan-checks.rendered` | 10 | 3 |
| `asset-pipeline.source` | 5 | 2 |
| `asset-pipeline.items` | 2 | 2 |
| `asset-pipeline.buildings` | 1 | 2 |
| `asset-pipeline.characters` | 7 | 2 |
| `asset-pipeline.layouts` | 11 | 2 |
| `asset-pipeline.audio` | 4 | 2 |
| `asset-pipeline.content` | 2 | 2 |
| `asset-pipeline.data` | 6 | 2 |
| `asset-pipeline.export` | 4 | 2 |
| `asset-pipeline.hub` | 2 | 2 |
| `asset-pipeline.runner` | 1 | 2 |
| `asset-pipeline.text` | 4 | 2 |
| `asset-pipeline.world` | 4 | 2 |
| `survivors.inspection` | 18 | 3 |
| `persistence.inspection.audio` | 14 | 3 |
| `campaign.inspection` | 11 | 3 |
| `camp.inspection` | 6 | 3 |
| `persistence.inspection.data` | 15 | 3 |
| `asset-pipeline.rendered` | 1 | 3 |

| Reason | Rows |
| --- | --- |
| phase baseline | 97 |
| declared input changed | 79 |
| due in this phase | 36 |
| affected by foundation, solo-proof | 6 |
| Critical smoke | 2 |
| affected by foundation, solo-rendered | 8 |
| affected by foundation, lan, lan-proof | 18 |
| affected by foundation, lan, lan-rendered | 7 |
| affected by asset-source | 24 |
| affected by inspection, asset-rendered | 1 |

### Omitted rows

118 rows. They are all planned and get no pass here.

| Reason | Rows | IDs |
| --- | --- | --- |
| Phase 11 owns the pending procedure | 43 | `survivors.lan.population.four-player`, `survivors.lan.conflicts.four-player`, `survivors.lan.succession.four-player` and others, see below |
| Phase 10 owns the pending procedure | 5 | release.physical-lan, release.reference-pc, release.endurance, A-38, A-47 |
| Phase 5 owns the pending procedure | 25 | `asset-pipeline.heldout.H02`, `asset-pipeline.heldout.H03`, `asset-pipeline.heldout.H04` and others, see below |
| Phase 8 owns the pending procedure | 14 | A-01, A-02, A-07, A-08, A-09, A-14, A-16, A-17, A-26, A-31, A-32, A-33, A-36, A-37 |
| Phase 9 owns the pending procedure | 15 | A-03, A-04, A-24, A-28, A-30, A-34, A-35, A-39, A-40, A-41, A-42, A-43, A-44, A-45, A-46 |
| Phase 6 owns the pending procedure | 4 | A-05, A-22, A-23, A-27 |
| Phase 7 owns the pending procedure | 12 | A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29 |

- Phase 11 owns the pending procedure: survivors.lan.population.four-player, survivors.lan.conflicts.four-player, survivors.lan.succession.four-player, TEST-11, TEST-12, campaign.lan.night.four-player, campaign.lan.rally.four-player, campaign.lan.outcomes.four-player, camp.lan.purchase.four-player, camp.lan.sales.four-player, camp.lan.sites.four-player, camp.lan.buildings.four-player, persistence.lan.join.four-player, persistence.lan.return.four-player, persistence.lan.loss.four-player, lan-checks.rendered.browser.four-player, lan-checks.rendered.moving-join.four-player, lan-checks.rendered.walkers.four-player, lan-checks.rendered.timing, lan-checks.rendered.timing.four-player, lan-checks.rendered.focus.four-player, lan-checks.rendered.admission, lan-checks.rendered.guest-lifecycle.four-player, lan-checks.rendered.host-end.four-player, lan-checks.rendered.host-loss.four-player, asset-pipeline.acceptance.judgments, asset-pipeline.heldout.H01, asset-pipeline.heldout.H12, asset-pipeline.heldout.H13, asset-pipeline.heldout.H15, asset-pipeline.heldout.H21, asset-pipeline.UIH.HUB-NAV.error, asset-pipeline.UIH.HUB-REGISTER.partial, asset-pipeline.UIH.CHARACTER-PREVIEW.populated, asset-pipeline.UIH.WORLD-ITEM-PREVIEW.populated, asset-pipeline.UIH.UI-TEXT-STATUS.long-text, asset-pipeline.UIH.AUDIO-AUDITION.populated, asset-pipeline.UIH.UI-FIXTURE-PREVIEW.populated, asset-pipeline.rendered.audio-audition, asset-pipeline.heldout.H27, asset-pipeline.heldout.H28, asset-pipeline.heldout.H31, asset-pipeline.rendered.packaged-relaunch.
- Phase 5 owns the pending procedure: asset-pipeline.heldout.H02, asset-pipeline.heldout.H03, asset-pipeline.heldout.H04, asset-pipeline.heldout.H05, asset-pipeline.heldout.H06, asset-pipeline.heldout.H07, asset-pipeline.heldout.H08, asset-pipeline.heldout.H09, asset-pipeline.heldout.H10, asset-pipeline.heldout.H11, asset-pipeline.heldout.H33, asset-pipeline.heldout.H34, asset-pipeline.UIH.HUB-NAV.loading, asset-pipeline.UIH.HUB-NAV.overflow, asset-pipeline.UIH.HUB-NAV.long-text, asset-pipeline.UIH.HUB-REGISTER.empty, asset-pipeline.UIH.HUB-REGISTER.loading, asset-pipeline.UIH.HUB-REGISTER.error, asset-pipeline.UIH.HUB-REGISTER.populated, asset-pipeline.UIH.HUB-REGISTER.overflow, asset-pipeline.UIH.HUB-REGISTER.zero-one-many, asset-pipeline.UIH.HUB-REGISTER.long-text, asset-pipeline.heldout.H29, asset-pipeline.heldout.H30, asset-pipeline.heldout.H32.

The acceptance scenarios (A-NN) of phases 5 to 9 are procedures. Their parts are proven by the rows above.

### Order

First the new window rows, one call after the other. The full pass follows only when these are clear.

1. `persistence.solo.screens` alone. It proves the input, the focus, Start with the real mouse, the pictures and the review file.
2. The group `survivors.lan`, 3 rows. Its driver changed and never ran.
3. One call each: `persistence.solo.play-on`, `persistence.solo.surfaces`, `persistence.solo.surfaces-large`, `persistence.lan.join`, `persistence.lan.return`, `persistence.lan.loss`.
4. The groups `persistence.inspection.data` (15 rows) and `persistence.inspection.audio` (14 rows).
5. Rows of older window drivers that changed and never ran since: `campaign.lan.night` and `campaign.lan.rally` (the time that the key is held, limit 1,900 ms), `campaign.solo.defeat` (the end of a run now also touches its saves), `camp.solo.window` (the panel that most other camp rows open first) and `survivors.solo.combat` (real aim and clicks after the new start screen).
6. The full pass: `check.cjs --phase-end --phase 9`, all 278 rows in the order of the runner, also the rows of 1 to 5 again.

**Before the full pass.** The orchestrator looked at the PC on 2027-01-01 at 05:29 local time, and the pass started after that. Nobody had touched the PC for 538 s, and it was not locked. Drive D had 44 GB free and drive C 84 GB. The plan asks for 35 GB. The other sessions had agreed to start nothing. These numbers come from the orchestrator and were written down later the same day (T-09-115).

One other session builds and tests without a window during these runs (U-175). A row that fails only by load or focus runs once more alone, and both results stay here.

## Runs

### First runs of the window rows, 2027-01-01

All of them ran on commit `2bda0ad149d95729d72c595942131e808f610c59` with a clean tree. Outside `.planning/` it is equal to the reviewed commit. "Row time" is the time of the group in the report. "Call" is the whole call with its build.

| Rows | Run | Result | Call, min | Row time, s |
| --- | --- | --- | --- | --- |
| `persistence.solo.screens` | `68be851b-0800-42f5-8080-beec2d5b3f4a` | pass | 1.7 | 39.6 |
| `survivors.lan`, 3 rows | `b0fc6ac2-8581-444a-a2b8-5e6d5011f4e1` | pass, 3 of 3 | 1.9 | 44.4 |
| `persistence.solo.play-on` | `067161ff-f351-45ea-983d-d758398b0c9d` | pass | 2.3 | 70.8 |
| `persistence.solo.surfaces` | `bede5d45-54b8-4a6d-9939-02d6e4485970` | **fail**, script | 1.8 | 38.2 |
| `persistence.solo.surfaces-large` | `7b24b218-cabb-4cfb-b9a8-7349a1b9e6e6` | **fail**, script, same place | 1.7 | 38.4 |
| `persistence.lan.join` | `8c4d78d9-b059-4605-842c-427748ad3efc` | pass | 1.9 | 50.2 |
| `persistence.lan.return` | `bff7cd43-d3ea-4212-996d-5d7ee1fa9421` | pass | 1.8 | 40.6 |
| `persistence.lan.loss` | `42269ac0-ce61-4e67-b307-0195f6943b32` | pass | 2.3 | 74.3 |
| `persistence.inspection.data`, 15 rows | `864f9c32-6a2f-4314-9342-1183a89481ef` | pass, 15 of 15 | 17.3 | 965.2 |
| `persistence.inspection.audio`, 14 rows | `4c20059a-05e3-44a5-8c19-710c8d835852` | pass, 14 of 14 | 21.9 | 1241.8 |
| `campaign.lan.night` | `4e0615ce-0161-4ba7-aa52-b7b6de2b2f06` | pass | 4.1 | 180.0 |
| `campaign.lan.rally` | `6631b1b1-526a-4c42-b51c-cff144d2de13` | **fail**, script | 1.9 | 46.7 |
| `campaign.solo.defeat` | `764be016-834d-47d7-9a67-023ebc58462f` | pass | 2.4 | 79.6 |
| `camp.solo.window` | `2ff8d6b5-728d-46a6-81d2-6e585daf8577` | pass | 1.7 | 36.0 |
| `survivors.solo.combat` | `39c51656-8551-4454-8f94-967faff69695` | pass | 1.5 | 26.3 |
| `campaign.lan.rally` again, before the repair | `a3b1f06b-8ea9-43a7-8de6-5eee0ded7318` | pass | 2.0 | 49.7 |

`basic.strict-build` and `basic.repository` passed on the same commit in run `62a6677d-e53b-4a34-9402-4f6f40b58ada`, and after the repairs on `8143d6f88fcc18119d77a0457e26dd21b4de4487` in run `893c5030-8f1f-4fda-bccb-01e4ee12198f`.

The logs of the single draws (`.ndjson` above 5 MB) of the passed runs are deleted to keep the disk free. Their pictures and reports are there. The failed runs are whole.

On 2027-01-01 at 13:13 (12:13 UTC) the large `.ndjson` logs of the finished runs were compressed in place by Windows. Their content is the same, and they open as before.

### Second runs of the open rows, 2027-01-01

All on commit `ca2be45d8888a1d13541bca0f54a2f788816f37f` with a clean tree. Outside `.planning/` it is equal to the reviewed commit `c9f8dd67`.

| Rows | Run | Result | Call, min | Row time, s |
| --- | --- | --- | --- | --- |
| `persistence.solo.surfaces` | `412b7204-4b0a-4aa7-b585-25544921a5a4` | pass | 2.7 | 96.1 |
| `persistence.solo.surfaces-large` | `e7deae9f-1a8f-4301-8b36-9cf63b815378` | **fail**, outside | 2.5 | 83.9 |
| `persistence.solo.surfaces-large` again, alone | `a9d70150-4da6-4462-bbc3-8599b0adc29d` | pass | 3.1 | 105.3 |
| `campaign.lan.rally` | `bbab5ea3-37a6-474b-813b-086aeed5aeab` | pass | 1.9 | 47.5 |

**Why `e7deae9f` failed.** The executor started the check of the desktop for the next row while this one still ran. That check minimizes all windows. The last draw of the game is from 05:12:43.9, and the check ran from about 05:12:44 to 05:12:47. A minimized window draws nothing, so the row ended with `RENDERED_DEADLINE`, and the driver said `DRIVER_PHYSICAL_CLIENT_RESOLUTION`. The pictures up to `victory-inventory` were taken before. Script and game have no part in it. The helper now refuses to start while a run is active.

In `bbab5ea3` the first picture of the refused recall was right. So the second picture of U-177 was not needed, and its path is proven only by its test.

The `.ndjson` files above 5 MB of the three passed runs are deleted. The failed run is whole.

### Quick runs before the full pass, 2027-01-01

Both on commit `5e590908183907820e6018435a64f298c2f2b9fa` with a clean tree, after the repair `677a23ba` of the typing helper.

| Rows | Run | Result |
| --- | --- | --- |
| `persistence.solo.screens` | `5d9bc8f2-b2ec-4670-9ea9-378f8594406f` | pass, 1 of 1 |
| `persistence.lan.join` | `bb2104e1-796e-4e41-8c03-8d179e366f0d` | pass, 1 of 1 |

`persistence.lan.join` types no address. It chooses the session in the list. What it types is the name of the run with 40 letters, and that name is whole. The typed addresses are in other rows, see the judgements.

### The full pass, 2027-01-01

Full pass: invocation 65a68009-7cc2-4022-918f-e16eb0d66c1b, revision 5e590908183907820e6018435a64f298c2f2b9fa.

| Value | Number |
| --- | --- |
| Status | **fail** |
| Selected | 278 |
| Passed | 276 |
| Failed | 2 |
| Blocked or not run | 0 |
| Tier 1 | 26 passed, 1 failed (`verification.runner`) |
| Tier 2 | 126 passed |
| Tier 3 | 124 passed, 1 failed (`campaign.solo.rally`) |
| Omitted | 118, all planned. The reasons and numbers are those of "Omitted rows": phase 11: 43, 10: 5, 5: 25, 8: 14, 9: 15, 6: 4, 7: 12 |
| Waiting for a person | 4 judgements (P1 to P4) of `asset-pipeline.rendered.hub-navigation` |
| Source | clean, not changed during the run, base `eedd6bc716171697a91dbb4d6bccc044840394bf`, 862 changed files |
| Time | 04:32:40 to 09:09:53 UTC, 277.2 min |
| `basic.pure` | **279.5 s of its limit of 360 s** |

Minutes of each group in the report:

| Group | Rows | Min |
| --- | --- | --- |
| basic | 4 | 6.9 |
| survivors: headless, solo, lan, packaged | 12, 7, 3, 1 | 1.4, 0.8, 0.7, 2.0 |
| camp: headless, headless with LAN, solo, lan | 20, 3, 10, 4 | 10.1, 1.7, 5.1, 2.0 |
| campaign: headless, headless with LAN, solo, expanded, lan | 13, 5, 6, 1, 3 | 18.6, 4.5, 5.4, 1.4, 4.4 |
| persistence: headless, headless with LAN | 6, 5 | 4.8, 2.3 |
| persistence: solo, surfaces, surfaces-large, lan | 2, 1, 1, 3 | 1.5, 1.7, 1.9, 1.8 |
| gameplay-checks: headless, rendered | 6, 9 | 0.3, 6.8 |
| lan-checks: headless, rendered | 19, 10 | 3.3, 2.0 |
| asset-pipeline: headless, rendered | 53, 1 | 32.5, 3.0 |
| hub rows: survivors, camp, campaign | 18, 6, 11 | 36.7, 7.5, 12.4 |
| hub rows: persistence data, persistence audio | 15, 14 | 15.4, 20.6 |
| verification: rules, engine, runner, pins, docs, state | 1 each | 49.0, 0.8, 2.3, 1.4, 1.6, 2.8 |

Both red rows stay failed rows of this pass, also when they pass later.

| Row | Message | Cause |
| --- | --- | --- |
| `campaign.solo.rally` | `RENDERED_DEADLINE solo the row of Camp main is taken` | **script** |
| `verification.runner` | `runner.process.timeout`: the output should contain `CHILD_TIMEOUT`, but was `FAIL 0/1 selected obligations` | **script** |

**`campaign.solo.rally`.** The report is the folder `27e410fc-2d9f-47ca-a0cb-0a40f178ef06` of the run.

- E opened the list of targets with two rows: "Main building" at height 514 and "People and items nearby (1)" at 558. Draws 6529 to 6531 show this.
- In draw 6532 `survivor-13` had walked out of reach, so the last row went. The list keeps its lower edge (U-38). "Main building" moved down to 558, and the title came to 514.
- The script had read the old place and clicked at 514, 108 ms after it let go of E. A press on the title does nothing by design. The list stayed open until the deadline.
- That the click met the title follows from the numbers and from the code of `TargetPanel`. No draw records the press itself.
- The game did what its contract says. This is not the fault of `campaign.lan.rally` of U-177.

**`verification.runner`.** The report is `.local/runs/verification/4d97e4a9-6c26-4585-96c3-fe340a215c14`. The inner report is inside its folder `runner.process.timeout`.

- The test starts a process that must hang, so that the runner ends it with `CHILD_TIMEOUT`. The process never started: `Win32Exception`, "The parameter is incorrect", because the folder it starts from has a path of 261 characters.
- xUnit makes the folder of the test assembly the current one. Windows starts no process from a folder with such a long path. The root of this worktree alone has 79 characters.
- It is no load. Alone on the same commit, on an idle PC, it failed in the same way (run `e6546de7-607d-446b-855c-e2318c4d8302` in `.local/runs/verification`).
- The test is older than this phase. It passed in phase 8, whose checkout had a shorter path.

### The last runs, 2027-01-01

All runs after the full pass that count, in the order of time. Each had a clean tree that did not change. The lines are in the form that the check of task 4 reads.

Repair pass: invocation 57b2db3a-2298-4fe7-b439-0d44255c9eb7, revision db84866d04f45f402a5f08ad894832cb1a9bffa8.

Repair pass: invocation b23317bc-7e24-42b4-a02b-20ee2d159b82, revision e11b9d9fc641c9d347d262dddaa9c1aa45e94a26.

Repair pass: invocation 4a383ee5-2266-4ed0-9319-898d44ac6f31, revision a0aaea21ee9c227314e2e01ec4e512277e9f6e42.

Repair pass: invocation 0c1d255b-9871-474a-986c-edbe6aa20aae, revision a0aaea21ee9c227314e2e01ec4e512277e9f6e42.

Repair pass: invocation 6b23c478-c675-47b6-a7f2-d617b2548d2d, revision a0aaea21ee9c227314e2e01ec4e512277e9f6e42.

Repair pass: invocation e4c2ac60-4add-44fe-93b7-f9896f4c576a, revision a0aaea21ee9c227314e2e01ec4e512277e9f6e42.

Repair pass: invocation 69f212b5-54b4-48a7-9652-66e758795c3a, revision a0aaea21ee9c227314e2e01ec4e512277e9f6e42.

| Run | Rows | Result | Time, UTC | Whole call |
| --- | --- | --- | --- | --- |
| `57b2db3a` | 75 without a window | **fail**, 74 passed, see "Runs after the review" | 11:23:42 to 12:18:16 | 54.6 min |
| `b23317bc` | `basic.strict-build`, `basic.repository`, `basic.pure` | **fail**, 2 passed, see there | 12:19:17 to 12:28:55 | 9.6 min |
| `4a383ee5` | `basic.repository` | pass, 1 of 1 | 12:56:25 to 12:59:58 | 213 s |
| `0c1d255b` | `basic.strict-build`, `camp.headless.walls` | pass, 2 of 2 | 13:31:43 to 13:33:49 | 126 s |
| `6b23c478` | `basic.pure`, alone | pass, 1 of 1. 6,128 of 6,128 tests in 281.5 s, limit 360 s | 13:33:50 to 13:39:35 | 345 s |
| `e4c2ac60` | `campaign.solo.rally`, alone and first | pass, 1 of 1 | 13:39:58 to 13:42:07 | 130 s |
| `69f212b5` | the other 40 rows with a window | pass, 40 of 40 | 13:42:08 to 14:09:51 | 27.7 min |

Groups of `69f212b5`, with start and end of each group and without the build:

| Group | Rows | s |
| --- | --- | --- |
| survivors: solo, LAN | 7, 3 | 47.0, 42.6 |
| campaign: solo, expanded, LAN | 5, 1, 3 | 314.7, 94.4, 274.4 |
| camp: solo, LAN | 10, 4 | 316.2, 108.3 |
| persistence: solo, surfaces, surfaces-large, LAN | 2, 1, 1, 3 | 82.7, 96.9, 106.4, 114.0 |

- `basic.pure` needed 281.5 s on a quiet PC, close to the 279.5 s of the full pass. So the reading of U-188 holds: the slow run `b23317bc` came from outside, and the limit stays.
- One start at 13:39 UTC was refused at once, because the review file was not named in the command. No row ran and no window opened.
- In both window runs the game refused no click and no key on the list of targets. About 95 lists were opened, and each was still when the script clicked. So the rule against a late hand is **not** proven by a row with a window. `camp.headless.walls` proves it in the real game without a window: one late click and one late key were refused, and `TargetSightTests`, `TargetChoiceTests` and `TargetFocusTests` prove the rest.

### Is there a pass for each row?

A script read the reports and the catalog and asked for each of the 278 rows: which is its newest result, and does the catalog name the row for a file that changed after that run? **No row is without a pass as its newest result.**

| Newest pass | Rows | Which |
| --- | --- | --- |
| On the last commit `a0aaea21` | 45 | All 41 rows with a window of "Rows that run again after the review", and `basic.strict-build`, `basic.repository`, `basic.pure`, `camp.headless.walls` |
| Older, and the catalog names no later change for the row | 106 | From `57b2db3a`: `verification.runner`, `.pins`, `.docs`. From the full pass: `verification.rules`, `.engine`, `.state`, the 53 rows of `asset-pipeline` without a window, `asset-pipeline.rendered.hub-navigation`, and the hub rows of persistence (29), campaign (11) and camp (6) |
| **Holds only by content**, from `57b2db3a` on `db84866d` | 68 | `basic.headless`, `survivors.headless.lan-privacy`, 22 of `camp.headless`, 18 of `campaign.headless`, `persistence.headless.lan.host`, 6 of `gameplay-checks` and 19 of `lan-checks` without a window. Reason: U-189 |
| **Holds only by content**, from the full pass on `5e590908` | 59 | 11 of `survivors.headless`, `survivors.packaged`, 10 of `persistence.headless`, 9 of `gameplay-checks.rendered`, 10 of `lan-checks.rendered`, 18 of `survivors.inspection`. Reason: U-190 |

22 files outside `.planning/` changed after the full pass, 10 of them after `db84866d`, and none after `f805504b`.

**Since the repairs of the two checks.** The table above is the state on `a0aaea21`. Now the newest pass of 89 rows is a later one:

| Newest pass | Rows | Which |
| --- | --- | --- |
| `98d9d7ed-f885-40ac-83e7-f0e3035e7d51` on `d690a233` | 1 | `basic.pure` |
| `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` | 24 | `basic.repository`, `basic.headless`, `survivors.packaged`, `campaign.headless.defeat`, `.victory`, `.lan.outcomes`, 11 of `persistence.headless`, 4 of `lan-checks.network`, `lan-checks.runner.tracer`, `asset-pipeline.layouts.camp`, `.map-warnings` |
| `8b34df45-b6b4-4f7d-9505-69ef5fa41565` on `22d2e1cb` | 7 | `persistence.solo` (4), `persistence.lan` (3) |
| `71452a2d-31ec-4db0-ae65-c686d7d5129d` on `22d2e1cb` | 53 | `survivors.solo` (7), `survivors.lan` (3), `camp.solo` (10), `camp.lan` (4), `campaign.solo` (7), `campaign.lan` (3), `gameplay-checks.rendered` (9), `lan-checks.rendered` (10) |
| `91936338-6e44-4e3e-b57f-74ee0756d6ae` on `f27fb408` | 2 | `lan-checks.adapters.discovery`, `.substitutions` |
| `ff2816db-7067-4f66-933c-7040aa27f41e` on `ce14a4a4` | 1 | `basic.pure`, newer than the run above |
| `9b4dd4a7-e0ca-44b8-9633-cc6cc359ad7b` on `ce14a4a4` | 5 | `basic.strict-build`, `basic.repository`, `basic.headless`, `survivors.packaged`, `lan-checks.network.discovery-profile`, newer than the runs above |
| `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` | 5 | `persistence.solo.screens`, `.surfaces`, `.surfaces-large`, `persistence.lan.join`, `.lan.loss`, newer than `8b34df45` |

`basic.strict-build` and `lan-checks.network.discovery-profile` passed in `c85f0cf5` too, and only their newest pass counts here. The other 189 rows keep the pass of the table above, with the reasons under "Rows that run again after the two checks".

**Why the 59 hold.** In the game only the list of targets changed (`TargetPanel` and its helper classes, and two constants in `ControlButton`).

- In the logs of the full pass the list of targets was never open in the rows of `survivors.headless`, in `survivors.packaged`, in the six solo rows of `persistence.headless` and in `lan-checks.rendered`. The drivers of `gameplay-checks` and of the hub rows of survivors do not press the key that opens it.
- The LAN rows of `persistence.headless` share one session. In it one guest had the list open for 5 draws, just before it rang the bell. Only `persistence.headless.lan.host` does that, and this row ran again in `57b2db3a`.
- With a closed list the record of a draw has four new values (`Still`, `Refused`, `Steady`, `RefusedKeys`) and no other difference.
- All 11 rows of `persistence.headless` also passed in `bf5017f0` on `72abf3e9`, after the first repair of the list.

This is a reason and not a run. Who does not want to rely on it repeats the 127 rows, see "How to reproduce". They take about 100 minutes, without the builds.

## Repairs

| Row | Cause | Repair | Proof |
| --- | --- | --- | --- |
| `persistence.solo.surfaces` and `persistence.solo.surfaces-large` | Script. `Setup/Rows/List/NightLength/Plus is cut`. `7327f84f` ends the long label of a step button with an ellipsis, as U-168 says. The judge did not know that place | `f08c5f36`: the judge accepts it there, only for the long test texts (U-176) | A new test fails without the repair |
| The same rows, two later views | Script. Found by the same walk without a window after the first repair. The title of the list of targets ends with an ellipsis since `740d33db`. The in-run menu scrolls with long texts, so its last three buttons were not in the picture | `f08c5f36`: the title is a named place of the judge, and the menu has the second view `run-menu-end` (U-176) | A new test for the title and the changed list of views fail without the repair |
| `campaign.lan.rally` | Script. `campaign-lan-rally-notice changed before its image`. In draw 1125 the notice was right, but the figure of `survivor-09`, 27 units from the camera, came one draw later. The row holds the messages back, so all of them arrive at once | `8143d6f8`: the same picture is taken once more, with the same rule (U-177) | A new test fails without the repair |
| Small points of round 9 in both repairs | Script. The second picture of the refused recall was also taken when the notice itself was wrong. A button of which a scrolled list draws two pixels counted as in view | `c9f8dd67`: the second picture comes only for a late figure, and each named button must be drawn whole with one pixel of slack (U-178) | New samples that the judges must refuse. The stricter judge passed in both sizes in a window |
| No row failed. Found in the picture `joining` of run `a9d70150` | Script. `write` did not wait until the field shows the text, so a click overtook the last letters of the address | `677a23ba`: `write` waits until the field with the focus shows exactly the text (U-180) | A new test fails without the repair |
| `campaign.solo.rally` of the full pass | Script. A row of the list of targets moved between the read draw and the click | `4567a5c4`: `takeTarget` clicks again, twice at most, and only when a later draw shows that the row has left the clicked place (U-181). Reader: one finding, a later move could hide an ignored click. Repaired in `cd32f151` | `TakeTarget_RowMovedBeforeTheClick_ClicksItsNewPlace`, five parts. The first fails without the repair with the message of the row. Two parts check that an ignored click on a row that stands still stays a fault |
| `verification.runner` of the full pass | Script. The test starts its hanging process from a folder with a too long path | `73d61a53`: the process starts from the root of the test files (U-182). Reader: no finding | The case `runner.process.timeout` failed before and passes now. The whole row passed in run `57b2db3a` |
| `basic.pure` of run `57b2db3a` | Script. xUnit shortens a text of more than 50 characters in the name of a test case with three middle dots. They are not ASCII, and the runner refuses such a name. Four reasons in `TargetFocusTests` were too long | `e11b9d9f`: the four reasons are shorter. No input and no expected value changed. Reader: no finding | In run `b23317bc` the listing passed and all 27 cases of the class passed |

These repairs did not change the game. The next one does. No limit, no selection and no row of the catalog changed.

After the repairs all tests of the drivers passed (1,291) and those of the runner (108). The repaired drivers also went through their whole rows without a window: `persistence.solo.surfaces` in 73 s, `persistence.solo.surfaces-large` in 77 s, `campaign.solo.expanded` in 59 s and `campaign.lan.rally` in 23 s. **Such a dry run is no proof of a row.** It has no real input and no pictures. It only shows that no further fault of the script waits behind the first one.

Who calls the changed functions: `endsOnPurpose` is used by `settledView` (all pictures of the older window drivers), by `whole` in `persistence-window.cjs` and by `camp-solo.cjs`. `refusedAway` is used only by `campaign.lan.rally`. The table of views is used only by the two `surfaces` rows.

Checks of the two last repairs. They ran before the commits, on a changed tree, so none of them counts as a pass of a row.

| Check | Run | Result |
| --- | --- | --- |
| Case `runner.process.timeout`, without the repair | `e6546de7-607d-446b-855c-e2318c4d8302` | **fail**, same message |
| `basic.strict-build` | `58f42ae1-8e56-44d1-a0e6-714045b8e879`, `000a7fe3-d522-4256-9409-1030d9b4c095` | **fail** twice: the place and then the length of a comment |
| `basic.strict-build`, comment repaired | `43f1dabc-a370-4f06-ac65-d4e1b52998cf` | pass |
| Case `runner.process.timeout`, with the repair | `291568a7-f46c-4895-b514-483dde645d26` | pass |
| Group `runner`, 32 cases | `89091738-2c30-47cd-9ff3-7d6a968dc001` | pass, 32 of 32 |
| All tests of the drivers | no report | pass, 1,298 of 1,298 |

### The rows of the list of targets

This is the fault of "Found while looking for the cause". The phase brought it, so the phase repairs it (U-184). Reader: four findings, see "What the reader found".

**The rule.** A press of the mouse counts when the same target, by kind and ID, stood at this point in every picture of the last 500 ms, or since the list opened. Otherwise it does nothing. It chooses nothing, moves no focus and does not close the list. So a place where nothing moved answers at once. The time is the clock of the view, taken once in each frame. The keys got their own rule after the review, see below.

| Part | Commit | What |
| --- | --- | --- |
| Game | `521d83d3` | `TargetSight` holds the rule and `TargetPicture` says what stands at a point. Both work without the engine. `TargetPanel` only asks. The record of a frame has the new values `Still` and `Refused` |
| Scripts | `72abf3e9` | `takeTarget` waits until the list stands still. It clicks again, twice at most, when the record says that the game refused the click and a draw shows that something moved. All clicks on these rows go through it |

**Red before, green after.** The decision first moved into `TargetSight` with the old behaviour. Then 11 of the new tests were red. `Press_RowSlidUnderThePointer_SendsNoSquad` said that a squad was sent. With the rule all are green. In `survivors-drivers.test.cjs` two of the four new parts were red with the old `takeTarget`. The two others check that a silent game and a game that refuses on still rows stay faults.

**The same in the real game without a window.** A probe opens the list at the left rally with "Send squad", "Tower 1 (left)" and "People and items nearby". The survivor walks away from the tower, so the row of the tower goes and "Send squad" slides to its place. The probe clicks there at once.

| State | Three tries |
| --- | --- |
| With the rule | Three times refused, the list stays open, no squad. Then `takeTarget` waits about 0.4 s, clicks, and the host accepts the squad |
| The same build with a wait of 0 ms | The first click closes the list, and at the second try the squad is out. So the wrong choice is real |

The walks without a window of `persistence.solo.play-on`, `campaign.lan.rally`, eight of ten rows of `camp.solo` and six of seven of `survivors.solo` went through. `camp.solo.window`, `camp.solo.people`, `survivors.solo.stash` and `campaign.solo.rally` stop there at a step after the list, and they stop at the same step without this repair. **These walks are no proof of a row.** They have no real input and no pictures.

| Check | Run | Result |
| --- | --- | --- |
| `basic.strict-build` before the rule | `27b6bf14-09d7-4e20-ad26-37d6368df561` | pass |
| `basic.strict-build` with the rule | `38c8bfcb-20da-4553-aa27-04781b5d01a8` | pass |
| Six touched test classes | no report | pass, 218 of 218 |
| All tests of the drivers | no report | pass, 1,303 of 1,303 |
| Tests of the runner | no report | pass, 108 of 108 |
| 20 rows without a window on `72abf3e9`, clean tree: `basic.strict-build`, `basic.repository`, `verification.docs`, `survivors.headless.lan-privacy`, the five rows of `campaign.headless.lan` and all 11 of `persistence.headless` | `bf5017f0-8750-4b9c-921c-463a78cf3334` | pass, 20 of 20, 16.6 min |

#### What the reader found

Each point was checked against the code first, and all four are right. Reader of the repairs: all four are repaired, with three new points, see "What the second look found".

| Point | What was wrong | Repair |
| --- | --- | --- |
| R10-01 | The focus keeps its target only while this target is there. When it goes, the focus passes to another row, and a key on its way down chose that row | `50493443`: no key chooses for 500 ms after that (U-185). A focus that the player moves ended the wait at first, and R10-05 changed this. The record has the new values `Steady` and `RefusedKeys` |
| R10-02 | `takeTarget` took an ignored click for a missed one when any row moved in the next seconds. It also believed the word of the game that something had moved | `cd32f151`: only the draws up to the second one after the click count, and they must show the move. A click that the game refused needs a move less than 500 ms before. A click that it did not refuse needs a move at least 500 ms before and a row that is away from the clicked place |
| R10-03 | No tracked test failed when the panel stopped asking for the rule | `50493443`: `TargetChoice.Point` takes the point and says what the press asks for. The panel and the tests call it. `cd32f151`: `camp.headless.walls` tries a late click and a late key in the real game |
| R10-04 | This page named too few rows that click the list | The sentence below is right now |

**Red before, green after.** With the new values in place but without the wait of the keys, 10 of the 17 cases of `TargetFocusTests` were red. `Key_FocusedTargetWent_SendsNoSquad` failed for Interact and for Enter. In `survivors-drivers.test.cjs` five new cases of an ignored or refused click were red with the old `takeTarget`, and two more with the first draft of the new one. Of the five new cases of the keys one was red with the old driver because it did not wait. Three were red because its message did not say whether the game ignored or refused the key.

**The late hand in the real game without a window.** `camp.headless.walls` opens the list beside the wall and the tower with the focus on the tower. The survivor walks out of its reach. At once the mouse presses the place where the tower stood, and Enter follows. The step was tried in a copy of the checkout. This is no proof of the row.

| State of the copy | Result |
| --- | --- |
| As committed, two runs | Both presses refused, 183 ms and 199 ms after the move. The list stays open. Later a click on the wall opens the wall. The whole row passed in 37 s and 40 s |
| The panel looks at the row under the pointer itself | `LATE_HAND_TAKEN` after 150 ms |
| The keys do not wait | `LATE_HAND_TAKEN` after 143 ms |

| Check | Run | Result |
| --- | --- | --- |
| `basic.strict-build` on `cd32f151` | `c09d56e7-82d9-4738-895c-c17ac1712f7a` | pass |
| Six touched test classes | no report | pass, 175 of 175 |
| All tests of the drivers | no report | pass, 1,318 of 1,318 |
| Tests of the runner | no report | pass, 108 of 108 |

The 20 rows of `bf5017f0` ran before these two commits.

#### What the second look found

Each point was checked against the code first, and all three are right. Reader of the repairs: all three are repaired, and there is no new point.

| Point | What was wrong | Repair |
| --- | --- | --- |
| R10-05 | An arrow on its way down was counted from the old rows, but it ended the wait, or no wait had started. So Down, Down, Enter could land on "Send squad" and pay 25 money | `c38d61c2`: each move of the focus makes the keys wait until 500 ms after the last change of the targets (U-186). That is one rule for the arrows and for the focus that passes on by itself |
| R10-06 | `clickMissed` looked at the whole list and could be asked again later. It excused a refused click on a row that kept its place, and a late refusal when the draws of the move were gone | `f02afa29`: it compares what stands at the clicked point and judges once, in the first draw after the click. A click that the game did not refuse must have met the title or a row that cannot be used |
| R10-07 | The new helper file `TargetPictures.cs` belonged to no group of tests. The catalog then selects every row of `verification`, also `rules`, `engine` and `state`, and this page did not say so | `c38d61c2`: the helper moved into `TargetSightTests.cs`, which only `basic.pure` runs. The catalog selects the three rows no more for the changes since `677a23ba` |

**Red before, green after.** Six cases of `TargetFocusTests` were red with the rule of U-185. Two others show that a target that flickers does not leave the keys dead. They were green before too and guard the new rule. In `survivors-drivers.test.cjs` three new cases were red with the old `clickMissed`. One of them draws more than 256 pictures after the click.

`camp.headless.walls` passed once more in a copy of the checkout, in 38 s. This is no proof of the row. The proof is run `57b2db3a`, see "Runs after the review".

| Check | Run | Result |
| --- | --- | --- |
| `basic.strict-build` on `f02afa29` | `fc7b07da-4ba0-474b-ad4f-23510d6cafc6` | pass |
| Six touched test classes on `f02afa29` | no report | pass, 185 of 185 |
| All tests of the drivers on `f02afa29` | no report | pass, 1,321 of 1,321 |
| Tests of the runner on `f02afa29` | no report | pass, 108 of 108 |

### Rows that run again after the review

Written before any of them runs. The list holds the two failed rows, every row whose impact paths in the catalog hold a changed file, and every row that uses the changed function. The times are those of the full pass without builds.

| Rows | Why | Window | Min |
| --- | --- | --- | --- |
| `campaign.solo.rally`, first and alone | It failed | yes | 1 |
| The other rows of `campaign.solo` (6) and `campaign.lan` (3) | Impact path | yes | 10 |
| `camp.solo` (10), `camp.lan` (4) | Impact path | yes | 7 |
| `persistence.solo` (4), `persistence.lan` (3) | Impact path | yes | 7 |
| `survivors.solo` (7), `survivors.lan` (3) | They use the same driver file, and `survivors.solo` opens the camp with the changed function | yes | 2 |
| `verification.runner` | It failed | no | 2 |
| `verification.pins` | Its tests use the changed test class, but not the changed mode | no | 1 |
| `gameplay-checks.core` (3), `gameplay-checks.runner` (3), `lan-checks` without a window (19) | Impact path of the folder of the C# tests | no | 4 |
| `basic` (4) | A C# file changed | no | 7 |

These are 41 rows with a window, about 27 min, and 31 rows without, about 14 min.

**Added for the repair of the list of targets.** No row with a window is new. All rows that click the list are among the 41: `campaign.solo.rally`, `campaign.lan.rally`, the ten of `camp.solo`, the four of `camp.lan`, `survivors.solo.stash`, `survivors.solo.life`, `survivors.lan.conflicts`, `persistence.solo.play-on` and both `surfaces`.

| Rows | Why | Window | Min |
| --- | --- | --- | --- |
| `campaign.headless` (18) | They open the list with E and choose with keys. The five with LAN also judge each value in the record of a guest, and two are new | no | 23 |
| `camp.headless` (23) | They open the camp and the sites through the list with keys. `camp.headless.walls` has the new step of the late hand | no | 12 |
| `survivors.headless.lan-privacy` | It opens the list with keys and counts its rows | no | 1 |
| `persistence.headless.lan.host` | It opens the camp through the list | no | 1 |
| `verification.docs` | The page of the shared game tests has a new sentence | no | 2 |

Now it is 116 rows: 41 with a window, about 27 min, and 75 without, about 53 min. The rule of the keys (U-185, U-186) reaches only rows that open the list, so it adds none.

`verification.rules`, `verification.engine` and `verification.state` are not in the list. For a short time the catalog selected them, because a new helper file of the tests belonged to no group (R10-07). Its content is now in a test class of `basic.pure`, and no file that the catalog names for the three rows has changed since their pass in the full run `65a68009`.

Not added, because they never open the list: the other rows of `survivors.headless` and `persistence.headless`, `survivors.packaged`, and the rows with a window of `gameplay-checks` and `lan-checks`. The catalog names them for each change of the game. The rows of the hub and of the assets use another scene or no game.

### Runs after the review

Both runs had a clean tree, which did not change during the run.

| Rows | Run | Commit | Result | Time |
| --- | --- | --- | --- | --- |
| The 75 rows without a window | `57b2db3a-2298-4fe7-b439-0d44255c9eb7` | `db84866d` | **fail**: 74 passed, `basic.pure` failed | 11:23:42 to 12:18:16 UTC, 54.6 min |
| `basic.strict-build`, `basic.repository`, `basic.pure` | `b23317bc-7e24-42b4-a02b-20ee2d159b82` | `e11b9d9f` | **fail**: 2 passed, `basic.pure` failed | 12:19:17 to 12:28:55 UTC, 9.6 min |

Minutes of each group in `57b2db3a`:

| Group | Rows | Min |
| --- | --- | --- |
| basic | 4, one failed | 2.5 |
| survivors: headless | 1 | 0.7 |
| camp: headless, headless with LAN | 20, 3 | 12.8, 1.8 |
| campaign: headless, headless with LAN | 13, 5 | 19.2, 4.4 |
| persistence: headless with LAN | 1 | 0.6 |
| gameplay-checks, lan-checks: headless | 6, 19 | 0.3, 3.6 |
| verification: runner, pins, docs | 1 each | 3.7, 1.7, 3.2 |

| Red row | Message | Cause |
| --- | --- | --- |
| `basic.pure` in `57b2db3a` | `TEST_DISCOVERY_ASCII` at a case of `TargetFocusTests` | **script**, repaired in `e11b9d9f`, see "Repairs". The row stopped at the listing after 2 s, so none of its tests ran |
| `basic.pure` in `b23317bc` | `CHILD_EXIT 3`, "Canceling the test session" | **outside**, a likely reading and not a proven one |

**`basic.pure` in `b23317bc`.** The listing has 6,126 tests. At the limit of 360 s the session was cancelled. 3,695 tests had passed by then and none had failed. The summary of the console counts one less. **The other 2,431 tests did not run**, so this run says nothing about them.

- The row was about half as fast as in the full pass. The 3,636 tests that both reports name took 161 s there and 356 s here, 2.2 times as long. At this speed the whole row needs about 10 minutes.
- The slowness is not in one place. Each of the 25 classes with the most time was 1.5 to 4 times slower. Nearly all of them have nothing to do with the repairs.
- Another session made videos on the same PC at that time. That fits, but nothing measured its load.
- The limit stays 360 s. The row runs again on a quiet PC. In the full pass it took 279.5 s.

**Why the other passes still hold.** `basic.strict-build` and `basic.repository` passed again on `e11b9d9f`. For the other 72 rows only four reason texts in `TargetFocusTests` changed after `db84866d`, and only `basic.pure` runs this class.

By its paths the catalog still names 25 of the 72 for this change: the three rows of `gameplay-checks.core`, the three of `gameplay-checks.runner` and the 19 of `lan-checks` without a window. Their impact path is the whole folder of the C# tests. Each of them starts one other test by its name, or the game, or a script. So their content did not change, and they did not run again.

### The wheel

The reader of round 10 noted that one notch of the wheel scrolls the list of targets by two rows, because the list took the press and the release of the wheel button. `25711ec4` repairs it: only the press scrolls, and the world gets neither (U-187). `9c1d4315` changes only test scripts: `takeTarget` reads the number of the row and its place from one draw, and the stand-in game of the key tests makes an arrow wait after a change, as the game does.

- The new test of the wheel was red on the old behaviour, for both directions. The new test of `takeTarget` was red on the old script.
- The case with the arrow is red with a driver that does not wait for `Steady`.
- No real wheel was turned. That Windows sends both events for a notch is known from the engine in general and was not measured here.
- On `9c1d4315`: 187 tests of the touched classes, 1,323 driver tests and 108 runner tests passed. The listing of the tests of `basic.pure` is valid, with 6128 tests. The strict build passed in run `e8d9d195-bec1-4191-b08d-4ce23accbdc8`. An earlier build, `3a203228-453e-4895-91cf-e0224e053057`, is red because the scripts were edited while it ran.

**Why the other passes still hold.** By its paths the catalog names all 72 rows, because the code of the game changed. U-189 gives the reason for each change:

| Change | What runs the changed lines |
| --- | --- |
| The wheel, `25711ec4` | Only a mouse button while the list is open. Of the rows without a window only `camp.headless.walls` does that, with the left button. Its way through the code is the same as before, but it runs again. No row without a window turns the wheel |
| The place of the row, `9c1d4315` | Only rows with a window, and none of them has run since the repairs |
| The stand-in game and two comments, `9c1d4315` | A driver test, which is in no row. The comments change nothing |

Rows that run now, with the times of their last runs:

| Rows | Window | Min |
| --- | --- | --- |
| `basic.strict-build`, `basic.repository`, `camp.headless.walls` | no | 2.4 |
| `basic.pure`, alone on a quiet PC | no | 4.7 |
| The 41 rows, see "Rows that run again after the review" | yes | see there |

### Repairs after the two checks

After plan 23 a security check and a UI check looked at the phase, see [09-SECURITY](09-SECURITY.md) and [09-UI-REVIEW](09-UI-REVIEW.md). Their findings are repaired in four commits that change the game. The passes above belong to the state before these repairs. What has run since stands in "Runs after the repairs".

| Commit | What changed in the game | Finding |
| --- | --- | --- |
| `e5597842` | A new failure of saving takes the older results away. No older good result stands while an exit save runs or has failed (U-193, U-203) | W3 |
| `fbeb3275` | Each file of the game is read with a limit (U-195) | T-09-46 |
| `44854b55` | The entry notice stands in the lower band over a full screen, and the page of an exit takes it away (U-194). `bandsKept` in `survivors-rendered.cjs` refuses it in any other place | N1, N5 |
| `1486e377` | Two weights and the error colour on the start screens and in the in-run menu, "Back" and "Dismiss" at 20 px. The page of a failed exit has the label `LastSave` (U-191, U-192) | W1, W2, N3 |

The fifth look of round 10 read these commits on `8c223941` and found R10-08. Three more commits change the game:

| Commit | What changed in the game | Finding |
| --- | --- | --- |
| `8aca2186` | "LAN discovery is unavailable…" has the error colour while the search fails (U-200) | R10-08 |
| `2c13ef07` | The sentence below "The run cannot start" has the error colour (U-201) | found by the search for more such sentences |
| `921b1f67` | `pack-index.json` is read with a limit. A missing and a too large list have their own message in the log (U-202) | suggestion of the fifth look |

**A record of a draw has no weight and no colour.** So no judge of a row with a window can see W1 and W2. The native test inside `lan-checks.network.discovery-profile` reads both from the real scene without a window: the weight of each text on the five start screens, and the colour of the lines on the menu, the LAN list, the Load screen and the in-run menu. Somebody has to look at the new pictures too.

**Red before, green after.** With the old code 8 of 55 tests of the notices failed. With the old judge the new case of `bandsKept` failed, and with the old game so did the static test of the lines that tell a failure. The native test was tried with one broken line each time and named each fault:

| Broken line | Run | Message |
| --- | --- | --- |
| Normal text keeps the weight of the font | `660774c1-55c2-46d3-bd9d-3d4e4c0d6cfc` | `START_WEIGHT_Menu_ProfileLabel` |
| The error colour is the usual one | `3d24af32-e695-4fd9-bcc7-745bd686ec70` | `BROWSER_REASON_COLOUR_Timeout` |
| The entry notice is higher than its band | `ad8e119a-7267-4649-a1cc-3200587a5c90` | `ENTRY_IN_BAND_(456, 692), (219, 25)` |

As committed, the row passed in run `7e0baddc-0244-4da3-9498-18a5ed73aec5`, before the commits and on the same files of the game. These four runs had a changed tree, so none of them counts as a run of the row.

The same was done for the two colours of the follow-up. The new checks failed with the old code, and with the repairs the row passed in run `c3646357-6659-4aed-ad9c-8fab88584ffe`. These runs had a changed tree too.

| Old code | Run | Message |
| --- | --- | --- |
| The failed search has the usual colour | `4733a57f-4af0-457a-bade-0dfe1549a450` | `BROWSER_SEARCH_COLOUR` |
| The sentence about a failed start has the usual colour | `2347fb33-818c-4ac8-9a0b-ec5705dd2403` | `SETUP_FAILURE_COLOUR` |

#### Walks without a window

The repaired drivers went through their rows in a copy of the checkout, as in U-175 to U-180. **This is no proof of a row.** It has no real input and no pictures.

| Rows | Result |
| --- | --- |
| `persistence.solo` (4), `persistence.lan` (3) | All went through |
| `camp.lan` (4), `survivors.lan` (3) | All went through |
| `camp.solo`: `sales`, `sites`, `repairs`, `main`, `night`, `danger`, `buildings`, `night-inside` | All went through |
| `survivors.solo`: `world`, `movement`, `inventory`, `combat`, `life`, `fight` | All went through |
| `campaign.lan.rally`, `campaign.lan.outcomes`, `campaign.solo.night`, `.defeat`, `.expanded` | All went through |
| `campaign.lan.night`, `campaign.solo.map`, `campaign.solo.victory` | Stopped where the script looks for colours in the picture. A walk without a window has only an empty picture |
| `campaign.solo.portal` | Stopped at "the club in the hand". It stops there in the same way with the game and the scripts from before the repairs, and it passed in a window then |
| `camp.solo.window`, `camp.solo.people`, `survivors.solo.stash`, `campaign.solo.rally` | Not tried. They stopped without a window before, see "The rows of the list of targets" |

#### Checks of the repairs

On `1208bfca` with a clean tree. They are no run of a row with a window.

| Check | Run | Result |
| --- | --- | --- |
| `basic.strict-build` | `a16a0ad9-6417-4135-9831-b29963dc4fff` | pass |
| 22 test classes: the touched ones, and those of the kept saves and older layouts | no report | pass, 401 of 401 |
| All tests of the drivers | no report | pass, 1,325 of 1,325 |
| `basic.repository` | `a75eed59-a14c-4874-b130-4fc2961c2038` | pass |

After the follow-up, on `f27fb408` with a clean tree where a run is named:

| Check | Run | Result |
| --- | --- | --- |
| `basic.strict-build`, `lan-checks.adapters.discovery`, `lan-checks.adapters.substitutions` | `91936338-6e44-4e3e-b57f-74ee0756d6ae` | pass, 3 of 3 |
| 6 test classes: the touched ones and their neighbours | no report | pass, 76 of 76 |
| All tests of the drivers and of the runner | no report | pass, 1,433 of 1,433 |

#### Runs after the repairs

| Run | Commit | Rows | Result |
| --- | --- | --- | --- |
| `0c43a102-4752-44ec-b6cf-4eb189c40e6c` | `8c223941` | `basic.pure` | pass. It runs again, because the follow-up changed the game and its tests |
| `aceb75a8-f505-4b19-b212-3bda2dd512f2` | `8c223941` | the other 26 rows without a window | **No result.** The orchestrator stopped it on purpose for the repair of R10-08. It gives no pass |
| `91936338-6e44-4e3e-b57f-74ee0756d6ae` | `f27fb408` | `lan-checks.adapters.discovery`, `lan-checks.adapters.substitutions` | pass |
| `98d9d7ed-f885-40ac-83e7-f0e3035e7d51` | `d690a233` | `basic.pure`, alone | pass. 16:54:28 to 17:00:49 UTC |
| `c85f0cf5-6450-4186-a0f8-31a872568ce3` | `d690a233` | the other 26 rows without a window | pass, 26 of 26. 17:00:50 to 17:18:40 UTC |
| `8b34df45-b6b4-4f7d-9505-69ef5fa41565` | `22d2e1cb` | `persistence.solo` (4), `persistence.lan` (3), in a window | pass, 7 of 7. 17:29:55 to 17:37:47 UTC |
| `71452a2d-31ec-4db0-ae65-c686d7d5129d` | `22d2e1cb` | the other 53 rows with a window | pass, 53 of 53. 17:38:27 to 18:09:03 UTC |

Between `d690a233` and `22d2e1cb` only `.planning/` changed. Each of these trees was clean and did not change during its run.

#### Rows that run again after the two checks

Written before any of them runs. The rule is the one of U-189 and U-190: a row runs again when it can run a changed line whose result it judges. The times are those of the last runs without builds.

| Rows | Why | Window | Min |
| --- | --- | --- | --- |
| `persistence.solo` (4), `persistence.lan` (3) | They show every changed screen: start screens, refused saves and joins, a lost host, the failed exit, the notices and the entry notice | yes | 7 |
| `camp.solo` (10), `camp.lan` (4), `campaign.solo` (7), `campaign.lan` (3), `survivors.solo` (7), `survivors.lan` (3) | `bandsKept` judges each picture with a full screen, and it changed. Many of these rows open the camp or the inventory within 4 s of the start, when the entry notice stands there | yes | 21 |
| `lan-checks.rendered` (10) | LAN list, refused joins, host end and host loss: their lines are written by the changed code | yes | 2 |
| `gameplay-checks.rendered` (9) | They go through the menu and the run settings, whose texts have new weights and sizes | yes | 7 |
| `basic` (4) | C# files of the game and of the tests changed | no | 10 |
| `persistence.headless` (11) | They judge the notices, the page of the exit, refused saves and the end of a session | no | 7 |
| `lan-checks.network` (5), `lan-checks.runner.tracer` | They start the game from its menu. `discovery-profile` holds the native test | no | 3 |
| `lan-checks.adapters.discovery`, `.substitutions` | Added after the follow-up (U-204). They are tests by name of `FoundationBrowser`, which changed | no | 1 |
| `campaign.headless.defeat`, `.victory`, `.lan.outcomes` | They go from the end of a run to the main menu. `victory` leaves by the page that saves | no | 3 |
| `survivors.packaged` | The only row without a window that plays the exported game. There each file comes out of the package, and the new limits meet it | no | 2 |
| `asset-pipeline.layouts.camp`, `.map-warnings` | Changed files are among their declared inputs | no | 1 |

These are 60 rows with a window, about 37 min, and 29 rows without, about 27 min. Each call needs a build of about 2 min more. `basic.pure` runs alone on a quiet PC (U-188).

**189 rows keep their pass by content:**

| Rows | Why the changes do not reach them |
| --- | --- |
| 12 of `survivors.headless`, 23 of `camp.headless`, 15 of `campaign.headless` | They read no notice of saving and no line of the start screens. Their dawn saves succeed, and then the list of notices is the same as before. Their runs start with the same bytes from the same files. The names in the record of a guest did not change |
| 6 of `gameplay-checks`, 11 of `lan-checks` without a window | Tests by name of the core, the profiles and the scripts, without the game |
| 51 of `asset-pipeline`, `asset-pipeline.rendered.hub-navigation` and the 64 hub rows | The hub is another scene. It does not use the changed classes, and no delivered file changed |
| 6 of `verification` | None of their inputs changed |

By its paths the catalog names the first two lines too. Who does not want to rely on this starts the full pass.

### Repairs after the new pictures

An agent opened all 131 pictures of run `8b34df45` at full size. It found five things, all older than the repairs of the two checks. Each was compared with [09-UI-SPEC](09-UI-SPEC.md) first.

| # | What the picture shows | What the contract says | Repair |
| --- | --- | --- | --- |
| F1 | "Back" and "Refresh" of the LAN list, 144 px wide, have 24 px | A button narrower than 200 px has 20 px | `0af2d4f3` (U-205) |
| F2 | "Not saved: …" and "… lost connection" have the bar of a warning and the usual text colour | A warning has `#FFB39E` in text and bar | `ac5a8940` (U-206) |
| F3 | Cancel of the joining page, Keep and "Delete save" have 20 px. They are 240 and 248 px wide | A button of 200 px and more has 24 px | `0af2d4f3` (U-205) |
| F4 | The line about the chosen session stands 4 px right of and below the place of the refusal | Nothing. It stands on its own ground, and the 4 px are the edge of that ground | none (U-207) |
| F5 | With long texts "Local profile" stands at the edge of the window, far from its list | The label and the list begin at the same place | `b8a1d9ec` (U-208) |

**Every button and every notice was asked, not only these.** `LookRegression` is a new part of the native check in `lan-checks.network.discovery-profile`. It reads the real screens without a window:

- each button of the main menu, the LAN list, the Load screen, the run settings and the joining page, against its width. The rows of the LAN list are left out, because their texts are labels of their own;
- each button of each page of the in-run menu, which must have 20 px;
- each kind of notice, its text and its bar;
- the place of the profile label, with a short name and with one of 40 Chinese letters.

It found one more fault: the buttons − and + of the run settings are 48 px wide and had 24 px. `0af2d4f3` repairs them too. The size now comes from the width in one place, `StartLook.Size`. A new screen that makes its button without it is found only when somebody adds the screen to the check.

| Check | Run | Result |
| --- | --- | --- |
| The new check with the old game | `d5738d9a-ebb4-46ed-8e78-427dce7f796d` | **fail**, as it should: `SIZE_` for Refresh, Back, Keep, Delete, Cancel, − and +, `NOTICE_COLOUR_` for Lost, HostSilent, WorldStopped and SaveFailed, `PROFILE_LABEL_` |
| The same with the repairs, before the commits | `05793c79-a5c9-4744-9454-f417a5d96b06` | pass |
| `basic.strict-build`, `lan-checks.network.discovery-profile` on `0af2d4f3`, clean tree | `fb1aac13-86ff-45f5-915b-85621ac6ebe2` | pass, 2 of 2 |
| 10 test classes: the touched screens and their neighbours | no report | pass, 186 of 186 |
| All tests of the drivers and of the runner | no report | pass, 1,433 of 1,433 |

Three builds before that were red by mistakes of their author: a line and a method that were too long, and a wrong name (`3f9e0187`, `39de24d2`, `01810660`). One start of the check on such a build was refused as blocked (`55a24dd6`). It gives no result.

**Who looks at the new sizes.** No judge of a row with a window sees a size or a colour, because the record of a draw has neither. So somebody has to open the new pictures of the rows below. That was done for 8 of them, see "Results of these rows".

#### Rows that run again after the new pictures

Written before they run. The rule is the one of U-189 and U-190.

| Rows | Why | Window | Min |
| --- | --- | --- | --- |
| `basic.pure`, `basic.headless`, `basic.repository` | The game and its tests changed | no | 10 |
| `basic.strict-build`, `lan-checks.network.discovery-profile` | The same, and the new check. **Both passed on `0af2d4f3`** | no | done |
| `persistence.solo.screens` | Run settings, the question before a delete, "Not saved" | yes | 1 |
| `persistence.solo.surfaces`, `.surfaces-large` | Every start screen with long texts, where a larger text needs more room, and the profile label | yes | 4 |
| `persistence.lan.join` | LAN list and joining page | yes | 1 |
| `persistence.lan.loss` | "… lost connection" | yes | 1 |

These are 5 rows with a window, about 7 min, and 3 rows without, about 10 min. Each call needs a build of about 2 min more.

**Why the others keep their pass.** By its paths the catalog names 182 rows for these three commits. The changes are the size of a text, the colour of a text and the place of one label. No record holds the first two, and the label moves only with a name or a text that is wider than its list.

| Rows | Why the change does not reach them |
| --- | --- |
| `persistence.solo.play-on`, `persistence.lan.return` | Their notices ("Saving…", "Saved", "You are back…") are no warnings. Their start screens are those of the rows above |
| `gameplay-checks.rendered` (9), `lan-checks.rendered` (10) | They pass the run settings and the LAN list. Each changed button has the same place and the same width as before with the delivered texts, so each click meets it. The scripts read texts, focus and places |
| `lan-checks.rendered.profiles` among them | It has a profile with a long name. There the label above moves with the list. No script reads the place of this label |
| `persistence.headless` (11) | They read the words of the notices, and the words are the same |
| The rows with a window of `survivors`, `camp` and `campaign` (34), the rows without a window of `survivors`, `camp`, `campaign`, and `survivors.packaged` | They pass the run settings by text and key, and no warning is part of what they judge |
| `gameplay-checks` and the other rows of `lan-checks` without a window | Tests by name of other classes, and games that open no changed screen or read none of its sizes |
| `verification` (6) | The project file of the C# tests is among their inputs, and it changed in one line. The line leaves the new file `LookRegression.cs` out, as it does with the other native checks. So these tests are built from the same files as before |
| `asset-pipeline.layouts.camp`, `.map-warnings` | They name the whole folder `style`. Of it they use the colours, and only `StartLook` changed |
| The hub rows, `asset-pipeline.rendered.hub-navigation` and the other row of `asset-pipeline` | The hub uses one changed class, `SoundBuses` in `FightStage.cs`, and only the parts of it that did not change |

#### Results of these rows

All ran on 2027-01-01. `ce14a4a4` differs from the reviewed commit `fc3b7962` only in `.planning/`, and the tree was clean.

| Run | Commit | Rows | Result |
| --- | --- | --- | --- |
| `5dae4a11-facd-480a-be82-c96b5a33b646` | `72322fae` | `basic.pure` | **fail**, 6,155 of 6,157 tests. `ReleaseBuild_HasNoFixtureAndNoAudit` and `ReleaseBuild_NamesNoFileThatIsLeftOut` were right: `LookRegression.cs` was part of a release build, and the release build failed (U-211) |
| `cd2613ae-e762-4969-ba61-127dae435797` | `72322fae` | `basic.headless` | pass |
| `0473c44b-1d3a-47b1-a61b-c82595ae91ef` | not clean | `basic.strict-build` | fail. A release build right before it had written its own list of packages into `packages.lock.json`. The file was put back. It says nothing about the game |
| `b775fe95-cc73-4d96-b4a7-c29b9de9a03d` | not clean, the repair before its commit | `basic.strict-build` | pass |
| `ad73ebe0-7f9e-4036-a93e-895468ad7489` | `ce14a4a4` | `persistence.solo.screens`, `.surfaces`, `.surfaces-large`, `persistence.lan.join`, `.lan.loss` | pass, 5 of 5 |
| `ff2816db-7067-4f66-933c-7040aa27f41e` | `ce14a4a4` | `basic.pure`, alone | pass |
| `9b4dd4a7-e0ca-44b8-9633-cc6cc359ad7b` | `ce14a4a4` | `basic.strict-build`, `basic.repository`, `basic.headless`, `survivors.packaged`, `lan-checks.network.discovery-profile` | pass, 5 of 5 |

**The pictures of the changed places.** The coordinator of the run opened 8 pictures of `ad73ebe0` at full size, and all are right: the question before a delete with long texts in both window sizes and with the delivered texts, the joining page, the main menu with long texts, the LAN list, the lost guest on the host, and "Not saved". The texts of 24 px fit. The tightest place is the question at 1280x720, which leaves 44 px on each side. The other pictures of this run were not opened.

### Views that the persistence rows do not show

The repairs of the two checks also changed lines that no picture of `8b34df45` shows. An agent looked for them in the pictures of `71452a2d`, with `3966900e-04df-48ff-a9d4-bb668fafe88a` in `.local/runs/gameplay-checks` and the folder `631ff629` for the rows of `lan-checks`. It searched the records for the words and then opened the pictures named here at full size.

| View | Picture | Seen |
| --- | --- | --- |
| "You now control…" over the camp window | `conflict-original-guest-1-2` (stash), `danger-cue-32` (people), `campaign-lan-camp-13` (stash with the victory card) | Right. One line in the lower band in the usual colour. It covers no button |
| "You now control…" in the play | `life-transfer-22`, `population-guest-1-1`, `moving-join-scene-1` | Right, in its place of the play |
| "Join cancelled…" | `cancelled-2` | Right, in the usual colour |
| The host ends the session | `host-end-scene-2` | Right. The sentence is "The host ended the session.", in the usual colour |
| "The run cannot start" | `capture-36` of `gameplay-checks` | Right. Title and reason have the error colour |
| A join without an answer, seen with them | `timeout-13` | Right, in the error colour |
| "Autosaved" | no picture | |
| A failed search for LAN sessions | no picture | |
| An error of a profile, and a setting that was not kept | no picture | |
| "Not saved" below "Save game" in the in-run menu | no picture | |
| "Dismiss" of the recovery line | no picture | |

The last five stand under "Not proven".

### Hosted checks

"Basic game checks" on GitHub runs the four rows of `basic` on Windows and on Linux after each push. **It was red on this branch from 2026-12-29 on, and this page did not say so.** The run noticed it only after the verification (U-213). The last green run is 52449694116 on `658391d8`. The first red one is 52458142757 on `e98dab95`.

| Where | Row | Cause | Repair |
| --- | --- | --- | --- |
| Linux | `basic.pure`, one C# test at each push | **A fault of the game.** A link to a folder that has the name of a save was not known as a link. Linux removed the link and said "deleted". The test is `SaveListTests.List_LinkWithTheNameOfASave_IsNotSeen` | `56f5144c` (U-214) |
| Linux | `basic.repository`, since 2026-12-31 (run 52913325063) | Two tests of `persistence-window.test.cjs` asked for the input driver, which refuses every system but Windows | `ba554594` (U-215) |
| Windows | `basic.pure`, in three runs (52996579384, 53085152754, 53185878180) | The C# tests reached the limit of 360 s | The tests do less work twice (U-217, U-218). The limit stays |

Other C# tests failed in single runs on both systems and were repaired on the way, the last one in `fc3b7962`. Two runs of 2026-12-29 (52533385292, 52578227987) had one more failure only on Linux. Its name is not known, and it did not come back. The newest run before these repairs is 53187995613 on `bbb50edf`: Windows passed, Linux failed with the two causes above.

A red row now prints the names of its failed tests first (`8a1029dd`, U-216).

**After the repair.** The hosted run 53210132702 on `48d634e1` is green on Windows (8:48 minutes for the whole job) and on Linux (7:23). Round 11 of [09-REVIEW](09-REVIEW.md) is clean on the same commit. Two tests came after it (U-219), and no game code. On `12a91637` the hosted run 53212107388 is green on both systems, with the link without a target on a real Linux. On this PC the four rows of `basic` passed on it (`a4126a2b`), a release build gave no warning, and the seven rows of `persistence.solo` and `persistence.lan` passed with real windows (`00e0b6c6`).

The verifier then asked for the row that plays the release build. It passed on `86a3b48d` (`207bca39`). All rows of three more groups without a window ran there too and passed: `camp.headless` 23 of 23 (`219e0a21`), `campaign.headless` 18 of 18 (`573ec507`) and `survivors.headless` 12 of 12 (`0a678573`).

**Times of the C# tests of `basic.pure`.** The old state is `bbb50edf`, the new one `f584a90b`. Both ran on this PC by turns. Another session worked there too, so a single number says little. In the copy of the old state 67 tests failed at once, because it lies in no git folder. So the old times are a little too short.

| Processors | Old state, s | New state, s | Less, on average |
| --- | --- | --- | --- |
| all 16 | 314.2, 305.3 | 243.2, 194.6 | 29 % |
| 4, like a smaller computer | 274.0, 324.7 | 260.2, 228.0, 260.1 | 17 % |

The hosted Windows computer needed up to 367 s for these tests. With 17 % less that is about 305 s. This is a calculation and not a run.

The game changed here for the first time after the reviewed commit `fc3b7962`: the link in `SaveFolder`, and the parts of U-218. Round 11 of the review read these changes and is clean.

**What ran again.** By its paths the catalog names 201 rows for these files. 15 of them really need it, and all passed:

| Run | Commit | Rows | Result |
| --- | --- | --- | --- |
| `ec852f7e-82ec-4321-bd4a-a6af836f9d00` | `f584a90b` | `basic.strict-build` | pass |
| `eb970585-75b2-46b4-bf3a-5f5c66f5f7ed` | `f584a90b` | `basic.pure`, alone | pass, 6,164 of 6,164 tests in 232.3 s. In `ff2816db` on `ce14a4a4` it was 306.9 s |
| `9523315c-1dc6-4d93-ba8a-0ad99b33d2d1` | `f584a90b` | `basic.repository`, `basic.headless`, the 11 of `persistence.headless` | pass, 13 of 13 |

The other rows keep their pass by content. The rows with a window show the same texts, pictures and places as before. The parts of U-218 give the same results as before, which C# tests compare directly. The link matters only to the list and the deletion of saves, and both are in the rows that ran.

## Open rows

None is red. Each row has a pass as its newest result, so none needs an issue. The rows that the last repairs made run again have passed, see "Results of these rows". The red rows of this page had their faults in tests, which are repaired here, or came from outside.

### Found in passed runs

Both were found in the pictures, not by a judge (U-179). The first is repaired in `677a23ba`. The second stays, because only the long test texts show it (U-180).

| Where | What | Kind |
| --- | --- | --- |
| `surfaces` and `surfaces-large`, view `joining`, run `a9d70150` | The page says `127.0.0.1:60`, but the script typed a port with five digits. The last three characters and the click on "Join address" came in the same frame (314). The engine takes a click at once and the letters after it, so the field had already lost the focus. In the two other runs of today the letters came one frame earlier. `write` in `persistence-steps.cjs` does not wait until the field shows the text. The older driver in `survivors-rendered.cjs` does wait | Script. The view is right, and nobody answers at port 60 either. In a slower frame the address can be too short, and then the row fails |
| `stash`, both sizes | The short name on the tile of an item has no limit to its width. With the long test texts it runs over the tiles beside it: "inspection label: Bow" lies over the clubs. `InventoryPaneTiles.Write` draws it directly, so it is in no record and no judge sees it. Since `5da259ca` the name comes from the catalog | Game, only with long texts. The delivered names fit, as `draw-window-stash-1` of run `2ff8d6b5` shows |

### Found while looking for the cause

**The rows of the list of targets move under the pointer.** When a target leaves the reach, its row goes and the rows above it slide down by one row (44 pixels at 1280x720). People walk, so this happens in normal play. A click in that moment meets the title and does nothing, or it meets the neighbour. Then the player opens the wrong thing, or pays 25 money for a squad. The keys had a fault of the same kind: the focus stays on its target only while this target is there, and then it passes to another row (U-185). This page said before that the keys are safe, and that was wrong. The list is new in this phase (09-17) and follows its contract, so no row failed for it. The game is unchanged, and the choice is open (U-183).

Later on the same day it was repaired (U-184, U-185), see "The rows of the list of targets".

## Proof for each requirement

The criteria R1 to R27 stand in [09-SPEC](09-SPEC.md). All test classes ran in `basic.pure`, run `ff2816db-7067-4f66-933c-7040aa27f41e` on `ce14a4a4`, with 6,157 of 6,157 tests passed. The number behind a class is the number of its passed tests. The last column has the newest pass of each row. Rows of `65a68009` and `57b2db3a` partly hold by content, see "Is there a pass for each row?".

| Requirement | Criteria | Test classes, with passed tests in `basic.pure` | Rows with their newest pass |
| --- | --- | --- | --- |
| WORLD-04 | R18 | `DawnOnceTests` 6, `SavedDaysTests` 1, `CampDawnTests` 18, `LateJoinTests` 18 | `persistence.headless.saves`, `persistence.headless.lan.join`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` |
| WORLD-06 | R19 | `ExplorationTests` 19, `CampaignMapTests` 29, `MapViewTests` 36 | `persistence.headless.lan.join`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.join`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| WORLD-07 | R1, R20 | `SaveServiceTests` 24, `WorldInputPolicyTests` 15, `RunMenuModelTests` 33 | `persistence.headless.saves`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.solo.play-on`: `8b34df45-b6b4-4f7d-9505-69ef5fa41565` on `22d2e1cb` |
| SESSION-01 | R12, R17 | `FoundationLanServicesTests` 11, `FoundationLanProtocolTests` 19, `DiscoveryAdaptersTests` 11, `ContentIdentityTests` 19 | `persistence.headless.lan.compatibility`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.headless.lan.host`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.join`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SESSION-02 | R13 | `LateJoinTests` 18, `JoinDrawTests` 4, `FoundationLanAdmissionTests` 8 | `persistence.headless.lan.join`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.join`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SESSION-03 | R13 | `LateJoinTests` 18, `DocumentPartsTests` 28, `FoundationLanLifecycleTests` 31 | `persistence.headless.lan.join`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.join`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SESSION-04 | R9, R15 | `FoundationLanAuthorityTests` 3, `LanGuardTests` 13, `RunSettingsTests` 17 | `persistence.headless.lan.host`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.headless.settings`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` |
| SESSION-05 | R14 | `SessionReturnTests` 49, `SessionNoticeTests` 14 | `persistence.headless.lan.return`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.return`: `8b34df45-b6b4-4f7d-9505-69ef5fa41565` on `22d2e1cb` |
| SESSION-06 | R16 | `OpenRunRecordTests` 31, `HostSilenceTests` 11, `FoundationLanLifecycleTests` 31 | `persistence.headless.lan.loss`, `persistence.headless.killed`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.loss`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SAVE-01 | R1, R2, R3 | `SaveServiceTests` 24, `SaveStoreTests` 42, `RunExitTests` 38 | `persistence.headless.saves`, `persistence.headless.exit`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.headless.lan.host`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` |
| SAVE-02 | R2, R4 | `SaveStoreTests` 42, `SaveListTests` 25, `LoadModelTests` 32 | `persistence.headless.saves`, `persistence.headless.list`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.solo.screens`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SAVE-03 | R5 | `SavedRunTests` 12, `SavedRunFieldTests` 1, `CampaignCoherenceTests` 140, `CampCoherenceTests` 15 | `persistence.headless.battle`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` |
| SAVE-04 | R6, R8 | `SaveFileTests` 37, `SaveStoreTests` 42, `SaveHoldTests` 7 | `persistence.headless.killed`, `persistence.headless.list`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.solo.screens`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SAVE-05 | R3 | `RunExitTests` 38, `ExitSaveTests` 9 | `persistence.headless.exit`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.solo.screens`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| SAVE-06 | R7 | `FrozenConfigurationTests` 6, `RuleSourceTests` 9, `SavedRunTests` 12 | `persistence.headless.settings`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` |
| SAVE-07 | R8 | `OldLayoutTests` 10, `OldLayoutItemTests` 6, `SaveConversionTests` 11, `FirstFormatTests` 5, `FirstFormatFightTests` 5 | `basic.pure`: `ff2816db-7067-4f66-933c-7040aa27f41e` on `ce14a4a4` |
| SAVE-08 | R8 | `OldLayoutTests` 10, `OldLayoutItemTests` 6 | `basic.pure`: `ff2816db-7067-4f66-933c-7040aa27f41e` on `ce14a4a4` |
| DATA-01 | R9, R11 | `ConfigurationFieldTests` 53, `RunSettingsTests` 17, `ClientFileTests` 45 | `persistence.headless.settings`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. the 6 rows `asset-pipeline.data.*`: `65a68009-7cc2-4022-918f-e16eb0d66c1b` on `5e590908` |
| DATA-02 | R11 | `ConfigurationFieldTests` 53, `ConfigurationUnknownFieldTests` 20 | `basic.repository`: `9b4dd4a7-e0ca-44b8-9633-cc6cc359ad7b` on `ce14a4a4`. the 6 rows `asset-pipeline.data.*`: `65a68009-7cc2-4022-918f-e16eb0d66c1b` on `5e590908` |
| DATA-03 | R10 | `ConfigurationErrorTests` 47, `ConfigurationTextTests` 36, `ConfigurationExampleTests` 4 | `persistence.headless.settings`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.solo.surfaces`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| DATA-04 | R23 | `ProfileSettingsTests` 19, `SoundSettingsTests` 8, `ControlSettingsTests` 8, `PictureSettingsTests` 8 | `persistence.headless.list`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233` |
| UX-01 | R4, R9, R22 | `LoadModelTests` 32, `SetupModelTests` 19, `StartSceneTests` 16, `RunMenuModelTests` 33 | `persistence.solo.screens`, `persistence.solo.surfaces`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| UX-02 | R21 | `TargetChoiceTests` 59, `TargetFocusTests` 27, `TargetKeysTests` 25, `TargetSightTests` 32, `ScreenClickTests` 28 | `camp.headless.walls`: `0c1d255b-9871-474a-986c-edbe6aa20aae` on `a0aaea21`. `persistence.solo.play-on`: `8b34df45-b6b4-4f7d-9505-69ef5fa41565` on `22d2e1cb` |
| UX-03 | R19 | `LateJoinTests` 18, `MapViewTests` 36 | `persistence.headless.lan.join`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.lan.return`: `8b34df45-b6b4-4f7d-9505-69ef5fa41565` on `22d2e1cb`. `survivors.lan.succession`: `71452a2d-31ec-4db0-ae65-c686d7d5129d` on `22d2e1cb` |
| UX-04 | R23 | `ControlBindingsTests` 12, `ControlSettingsTests` 8, `ControlsPageModelTests` 6, `ProfileSettingsTests` 19 | `persistence.headless.list`: `c85f0cf5-6450-4186-a0f8-31a872568ce3` on `d690a233`. `persistence.solo.screens`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| UX-05 | R22 | `LongTextPlanTests` 8, `NoticeFrameTests` 25 | `persistence.solo.surfaces`, `persistence.solo.surfaces-large`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| UX-06 | R25 | `WarningTests` 5, `NoticeLedgerTests` 29 | `persistence.lan.loss`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4`. 9 hub rows of the sounds: `65a68009-7cc2-4022-918f-e16eb0d66c1b` on `5e590908` |
| UX-07 | R24 | `PlayerTextTests` 27, `PersistenceCopyTests` 8, `CampCopyTests` 11, `InventoryTextsTests` 15 | `persistence.solo.surfaces`, `persistence.solo.surfaces-large`: `ad73ebe0-7f9e-4036-a93e-895468ad7489` on `ce14a4a4` |
| ASSET-04 | R26 | none, the driver has its own tests | the 29 hub rows of the phase: `65a68009-7cc2-4022-918f-e16eb0d66c1b` on `5e590908` |

What the proof does not reach:

- **SESSION-01** also speaks of Linux. Every run of this page was on one Windows PC. On Linux only the rows of `basic` run, on the computer of GitHub, and they were red there. See "Hosted checks".
- **SAVE-07 and SAVE-08** speak of saves of an older format. There is none, because this is the first release. The tests use a made-up older format and two real saves of format 1.
- **UX-06** speaks of what a player hears. An agent hears nothing.
- **Three and four players in windows** are proven only without a window and in C# tests.

### Edges and prohibitions

`node src/godot-game/tools/game-tests/edge-check.cjs 09` ends with exit code 0 and says `"expected": 53`. So each of E001 to E053 has exactly one test. All 53 tests passed in `basic.pure`, run `6b23c478`.

**N-01, no network address in a save.** The judge `addresses` read 16 unpacked saves and found none. The reports do not count them. The numbers come from the steps in the scripts of the rows, which all passed.

| Row | Judged saves |
| --- | --- |
| `persistence.headless.battle` | 3 |
| `persistence.headless.exit` | 4 |
| `persistence.headless.settings`, `.killed` | 1 each |
| `persistence.headless.lan.host`, `.lan.return` | 2 each, the manual one and the one of the exit |
| `persistence.headless.lan.join`, `.lan.loss` | 1 each, of a dawn |
| `persistence.lan.return` in a window | 1 |

**N-02, no path of the host in a text for a guest.** The judge `paths` read every drawn text of each guest in the window rows, and every line of the record of a guest in the rows without a window. It found none. The counts are in the reports.

| Row | Searched draws or lines, one number for each guest or game |
| --- | --- |
| `persistence.lan.join`, `.return`, `.loss` in a window | 1,113; 662; 2,048 |
| `persistence.headless.lan.compatibility` | 1,405; 83 |
| `persistence.headless.lan.host` | 1,115; 676; 351; 2,411 |
| `persistence.headless.lan.loss` | 1,208; 6,089; 3,037 |

`exit`, `killed`, `list` and `settings` use the same judge for the texts of their screens.

### Not proven

- **No person played in any run of this page.** All keys and clicks came from a script, and all pictures were judged by an agent.
- Nobody turned a real wheel over the list of targets. That Windows sends two events for one notch was not measured here.
- The late click and the late key on the list of targets are proven in the game without a window and in C# tests. No person tried them. The 500 ms are a reasoned value and not a measured one.
- Four players in windows (phase 11), two real computers and real Wi-Fi (phase 10), mixed systems, a power cut.
- **Linux.** No row with a window, no LAN row and no save row of this phase ran there. The hosted checks build the game on Linux and run its C# tests and one game without a window. They were red on this branch since 2026-12-29, and one of the causes was a real fault of the game. The repair is proven there: the hosted runs 53210132702, 53212107388 and 53214016759 are green on Linux.
- How the sounds sound.
- **No picture shows these five views since their repairs:** "Autosaved", a failed search for LAN sessions, an error of a profile and a setting that was not kept, "Not saved" below "Save game" in the in-run menu, and "Dismiss" of the recovery line. The native check reads the colour of the failed search and the text size of Dismiss. The colour of an error of a profile or setting is held by a static test of its line. C# tests hold that "Not saved" in the menu counts as an error, and its colour was only read in the code. No new view was made for them (U-209).
- The text sizes, the colour of a warning and the place of the profile label after `0af2d4f3` are proven by the native check and by 8 pictures of run `ad73ebe0`, which the coordinator of the run opened. The other pictures of that run were not opened.
- The checks that only the pictures of 09-22 show were not seen again after the repairs of this plan. In the game those repairs changed only the list of targets.

## Judgements by an agent; the creator's review is open

An agent opened the pictures named here. No person has looked at them. Where it says "sheets", four pictures stood on one sheet at half size, so small letters were not judged there.

| Run | Seen | What they show |
| --- | --- | --- |
| `68be851b` screens | 18, full size | The name of 40 Chinese letters is whole on each page. Focus, main button and selected row look different. An empty night length locks Start. "Saved" and "Not saved" with Dismiss. Both reasons of a refused save, with both load buttons off. The page after a failed exit save |
| `b0fc6ac2` survivors.lan | 15, sheets | Two players with labels, the stash, the panel that closes, the spectator card before and after its wait, the notices of a takeover |
| `067161ff` play-on | 9, sheets, the card at full size | The surfaces are whole. The clock stands above the cover. Health falls while a surface is open. Two targets in the list. The victory card with a faint red edge |
| `bede5d45` and `7b24b218` surfaces | 8 of the first, sheets | The pages before the fault with texts of double length: main menu, settings, sound, picture, controls, saves, LAN list, joining. Nothing is cut or covered. The others were not opened, because both rows take all pictures again |
| `8c4d78d9` join | 9, sheets | The reasons of a refused session, a run name of 40 letters on two lines, a label with Latin, Cyrillic and Chinese letters |
| `bff7cd43` return | 6, sheets | "You are back as Survivor 3", and the two takeovers after a death |
| `42269ac0` loss | 5, sheets | The red clock at dusk, "Guest 2 lost connection" on both screens, the main menu of the guest with its reason |
| `864f9c32` data | 19 of 49, sheets. Most others repeat the open and the reset page | Each chosen state has its name in the head line. Long lists reach their last line in both ways |
| `4c20059a` audio | 22 of all, sheets | Play, stop, mute, day and night, the number field of a rule, the map states, long names, an unknown sound with no results |
| `4e0615ce` night | 10, sheets | Both players in one place and apart, the map with both, dusk with "!", the night with zombies and the guard on the tower |
| `a3b1f06b` rally | 9, sheets, the notice enlarged | The squad ready, out, refused, on its way back, out again, and the refused recall |
| `764be016` defeat | 3, sheets | The red edge with 78 health, the defeat card with three buttons, the new run |
| `2ff8d6b5` camp window | 6, sheets | Stash, a bag with the menu of an item, food, main building, people, people at dusk |
| `39c51656` combat | 5, sheets | Ready, drawn with the dotted path, fired, no arrows, the worn defense |
| `412b7204` surfaces | 42 of 42. `setup-solo`, `run-menu`, `run-menu-end`, `targets`, `stash` and `load-damaged` at full size, the others on sheets | The signs - and + of each step button can be read beside the long texts. The two pictures of the in-run menu show all seven buttons whole: Resume, Save game, Sound and Picture in the first, Picture, Controls, Leave and Quit in the second. The title of the list of targets ends with an ellipsis, its rows are whole, and both survivors are visible. The names on the stash tiles overlap |
| `a9d70150` surfaces-large | 42 of 42. `setup-solo`, `run-menu`, `run-menu-end` and `targets` at full size, the others on sheets | The same places and the same line breaks as in the small size, with sharper letters. The joining page shows the short address |
| `bbab5ea3` rally | 9 of 9. The notice at full size, the others on sheets | The squad ready, out, on its way back, refused and out again, on both screens with the same facts. "Squad not recalled: You are out of reach." is whole |
| `65a68009` full pass, persistence | All of play-on, screens, join, return, loss, both surfaces. The stash, its page change and `joining` at full size, the others on sheets | The same as in the single runs. With the delivered texts each name on a stash tile stands inside its tile. "Machete" fills its tile from edge to edge. Each typed address is whole: `127.0.0.1:49569` in return and loss, `127.0.0.1:51019` and `127.0.0.1:50306` on the two joining pages |
| `65a68009` full pass, other game rows | One picture of each row of survivors, camp and campaign, on sheets. `campaign.solo.rally` has none, because it failed before its first picture | The world, the inventory with a split, the stash, people, food sales, main building, sites, the portal, the squad, day and night, the in-run menu, the defeat and the victory card |
| `65a68009` full pass, gameplay-checks and lan-checks | 9 of 288 and 9 of 32, sheets | Main menu, new solo run also with "The run cannot start", the world from several places. The LAN list with a long name, two players in one world, "The host ended the session." and "The connection to the host was lost." |
| `65a68009` full pass, hub rows | One picture of each of the 64 rows, sheets | Each open resource has its name in the head line, with the states empty, loading, error and long text |
| `0afa152a-df48-4e20-8539-593e0d94af60` in `.local/runs/asset-pipeline`, hub navigation | 11 of 15, sheets | All eight categories with their number of results, the open detail text, the death effect as a small dot and then gone. The four judgements P1 to P4 stay open for a person |

### Pictures of the last runs

An agent opened them, no person. "Sheets" has the meaning from above.

| Run | Seen | What they show |
| --- | --- | --- |
| `e4c2ac60` `campaign.solo.rally` | 13 of 13, full size | These pictures did not exist before on this build, because the row failed before its first picture in the full pass. The prompt says in this order: no known portal, 7 of 8 warriors ready, "Need 25 carried money; you carry 0.", ready, "Recall squad · free", "Returning · 8 warriors on the way". Then the stash, and the portal whole, hit, with its beam twice, and as a ruin. Each line is whole and nothing covers the prompt |
| `69f212b5` list of targets | 3 of 3, full size | `play-on`: "Wall 1 (left)" and "Tower 1 (left)", the first with the focus. Both `surfaces` rows: the long title ends with an ellipsis, the rows are whole, and "Send squad" is grey with its reason. The own survivor is visible each time |
| `69f212b5` persistence | 131 of 131, sheets | The same screens as in the full pass, with the same places |
| `69f212b5` survivors, camp, campaign | One picture of each of the 33 rows, sheets | The world, a split stack, the stash, combat, the spectator card, the portal, the in-run menu, the defeat card, people, food, sites, the barracks at night, two players at a rally |

**Only three rows take a picture of the open list of targets.** The groups `survivors`, `camp` and `campaign` open it too, but they keep no picture of it, so there is nothing to look at.

Seen besides, no fault of a row:

- At the rally the own survivor stands inside the group of warriors. Before the squad leaves, only the label tells which one it is.
- The see-through deer of point 4 of issue 53 stands beside the ruin.
- In the pictures of the beam a few dark pixels of debris lie over the line "Load" of the HUD.

### The rendered checks of the UI contract

The 13 checks and the four backstops of [09-UI-SPEC](09-UI-SPEC.md). `W` is run `69f212b5-54b4-48a7-9652-66e758795c3a`. The names are those of the pictures. "09-22" is the table "Pictures" in [09-REVIEW](09-REVIEW.md), made before the repairs of this plan. What only 09-22 shows was not seen again. The result is the word of an agent.

| Check | Pictures | What is seen | Result |
| --- | --- | --- | --- |
| 1. Main menu | `W`: `screens-menu-1`, `surfaces-menu-1` in both sizes. 09-22: the recovery line | The name of 40 Chinese letters is whole in its wide list. Six buttons in two columns | good |
| 2. Run settings | `W`: `screens-setup-wrong-9`, `screens-setup-clean-10`, `surfaces-setup-solo-14`, `-setup-wrong-15`, `-setup-locked-42`. 09-22: 30 minutes and the other errors | 29.5 minutes stands in its field. An empty night locks Start and names file, field, value and reason. The locked form has no buttons at its values | good |
| 3. Buttons of the Load screen | `W`: `surfaces-load-38` in both sizes | The five buttons stand side by side, also with four lines of text | good |
| 4. Load screen | `W`: `screens-load-14` to `-question-17`, `surfaces-load-empty-11`, `-load-foreign-39`, `-load-damaged-40`, `-question-41`. 09-22: exactly one run, the question for a whole run | A run name of 40 letters is on two lines. Damaged and incompatible rows are red and say why. Keep has the focus | good |
| 5. In-run menu | `W`: `surfaces-run-menu-30`, `-run-menu-end-31`, `join-host-menu-3`, `play-on-menu-22`, `play-on-controls-24`. 09-22: the save line with a failure | The clock stands above the cover. The host reads the name and the address. In a hosted game with a long name the list must be scrolled to reach "Quit game" | good, see the question for the creator |
| 6. Exit save | `W`: `screens-saving-13`, `screens-exit-failed-18`, `surfaces-leave-33`, `-exit-failed-34`. 09-22: the question before Quit | The reason, the last good save and the three choices are whole | good |
| 7. Notices | `W`: `screens-saved-11`, `screens-save-failed-12`, `loss-dusk-5`, `loss-dusk-12`, `loss-lost-6`, `loss-lost-13`. 09-22: four players, each panel, the drag, three notices at once | The stack stands at the top right, and in the inventory in the free band below. It covers no control there | good |
| 8. LAN list and joining | `W`: `join-refused-1`, `join-list-2`, `join-loading-3`, `join-entry-4`, `return-back-7`, `return-control-dead-9`, `return-spectator-8`. 09-22: each other refusal, the waiting card | "Incompatible: other game content", the long name on two lines, Cancel, "You are back as Survivor 3." | good |
| 9. List of targets | `W`: `play-on-targets-26`, `surfaces-targets-17`. 09-22: seven rows, over the victory card, both ends of the world | See above | good, seen before the repairs for all but two rows |
| 10. Defeat screen | `W`: `surfaces-defeat-37`, `campaign-expanded-defeat-7` | Three buttons, with long texts one below the other | good |
| 11. Three looks | `W`: `screens-menu-1`, `screens-load-14`, `surfaces-setup-solo-14` | The focus has an outer frame, the main button is filled, the selected row has a bar at its left | good |
| 12. Name labels | `W`: `join-label-2`. 09-22: four players close together | "Anna Анна 森林" is whole over the figure | good |
| 13. Longer texts | `W`: all 84 of both `surfaces` rows | Nothing that a player needs is cut. Known places under "What looks wrong although the row passed" | good |
| UI 25 | `W`: `loss-dusk`, `loss-lost`. 09-22 for the other panels | As 7 | good. Three notices of other kinds cover something for a moment, see below |
| UI 26 | `W`: both `surfaces` rows | Run settings and Load are complete in both sizes | good |
| UI 42 | `W`: both `surfaces` rows | As 13 | good |
| UI 44 | `W`: `loss-dusk-5`, `loss-dusk-12`, `loss-lost-6`, `loss-lost-13` | With the volume at 0 and the inventory open: the red edge, the red clock with "! Night is close", "Guest 2 lost connection". No text about the portal | good. Whether the silence about the portal is right, is a check of the creator |

### Sounds of the audio rows

An agent hears nothing. The 14 rows of `persistence.inspection.audio` ran in the full pass `65a68009-7cc2-4022-918f-e16eb0d66c1b`, and the record of each row says what the game played. **Whether it sounds right is open, for the ear of the creator.**

| Row | What played, and when |
| --- | --- |
| `heldout.H25` | `portal.active-spawn.open` once, after Play. Then the loops in pairs: forest day with local fire, forest night with wind, forest day with local fire again. Stop ends all. With `DT-24` forest night with local fire three times and forest day alone twice, in turn |
| `heldout.H26` | `portal.active-spawn.active-loop`, **with mute on**, so nothing could be heard. Stop ends it |
| `heldout.H19`, `.H24` | No sound was played. The pages of the sounds open and show their facts |
| `heldout.H20`, `.H22`, `.H23` | These rows show texts, menus and the map and play no sound |
| `UIH.AUDIO-AUDITION` `.empty`, `.loading`, `.error`, `.partial`, `.overflow`, `.zero-one-many`, `.long-text` | No sound was played. They check the page of the sounds: its list, its reasons and when Play is off |

What looks wrong although the row passed:

- **Hub, DT-24, `compatibility.current`:** the label of one item lies under the label of its neighbour. Older than this phase. It is filed as issue 66.
- **Hub:** the line "Critical visual warning" is cut by the lower edge of the panel until the page is scrolled. The detail line below the buttons starts a few pixels cut. In the first picture a tooltip lies over the list of files.
- **Host menu in a LAN game:** with a long run name and two addresses the menu needs its scroll bar, and "Quit game" lies below the edge.
- **Refused recall:** the notice covers the lower edge of the stamina bar and the first word of "Move speed". Its place (24, 76) comes from the contract of phase 8. The same in run `bbab5ea3`.
- **Map with long texts:** the notice of a takeover covers the words of two entries of the legend until it goes. The view `map-note` is made for this notice.
- **Name of a run with long texts:** it is only "'s camp" with the ending of the test text, because that leaves no room for the name of the profile. Round 8 knew this. The delivered text has room.
- **Victory card with long texts:** it covers the first line of the label over the own player. Only with the test texts, seen in both sizes of the full pass.
- **Alarm in the camp:** its notice covers the stamina bar and the load until it goes. It is the same place as the refused recall.
- **Stash tiles:** there is no room left for a longer name on a tile of one cell. The widest names, "Machete" and "Hammer", are as wide as the tile. The tiles overlap with the long test texts, as before (U-180).

## Measurements

| Value | Measured | Limit |
| --- | --- | --- |
| Time that the key is held in `campaign.lan.rally`, run `a3b1f06b` | 984 ms and 337 ms | 1,900 ms |
| The same in run `bbab5ea3` | 976 ms and 334 ms | 1,900 ms |
| `persistence.lan.loss` | 74.3 s with start and end | the allowance of its row stays |
| `persistence.solo.surfaces` | 96.1 s with start and end | the allowance of its row stays |
| Slowest new persistence window row, `persistence.solo.surfaces-large` | 105.3 s with start and end | the allowance of its row stays |
| `basic.pure` in the full pass | 279.5 s. It was 257 s before the phase | 360 s |
| `basic.pure` in run `b23317bc` | cancelled at the limit, after 3,695 of 6,126 tests | 360 s |
| `basic.pure` in run `6b23c478`, alone on a quiet PC | 281.5 s for 6,128 tests | 360 s |
| `persistence.solo.surfaces-large` in run `69f212b5` | 106.4 s with start and end | the allowance of its row stays |
| `persistence.lan`, three rows in run `69f212b5` | 114.0 s with start and end | the allowances stay |
| Strict build in run `0c1d255b`, for the quick check of a change | 72.9 s, and 3 to 10 s for one test class | 120 s |
| The 41 rows with a window | 29.9 min in two calls | planned were about 27 min |

The allowances of the new rows are far above 1.4 times these times. They stay as they are.

## How to reproduce

All commands start at the root of a checkout of the branch. Minutes are those of the development PC.

**Setup.** Windows, the tools of [Development setup](../../../docs/workflow/setup.md), and `KZ_GODOT` with the path of the console program of Godot 4.7.2 in front of each command. The tree must be clean. Nothing else builds or tests in this checkout during a run, and no file changes.

**For rows with a window:** one monitor with at least 2,700 x 1,780 free pixels, no other window in front, and nobody at mouse and keyboard. They also need the file `.local/temp/persistence-review.json`, which Git ignores:

```json
{
  "revision": "<full ID of HEAD>",
  "reviewedRevision": "<the field revision of 09-REVIEW.md>",
  "reviewer": "<the field reviewer of 09-REVIEW.md>",
  "status": "clean"
}
```

It may be written only when `git diff --name-only <reviewedRevision>..HEAD -- . ":(exclude).planning"` prints nothing. Else code changed that nobody has read.

`T` is `src/godot-game/tools/game-tests`.

| Step | Command | Minutes | Expected |
| --- | --- | --- | --- |
| 1 | `node T/edge-check.cjs 09` | below 0.1 | exit code 0, `"expected": 53` |
| 2 | `node T/check.cjs --case basic.strict-build,basic.repository` | 5 | `PASS 2/2` |
| 3 | `node T/check.cjs --case basic.pure`, alone on a quiet PC | 6 | `PASS 1/1`, below 360 s |
| 4 | `node T/check.cjs --group persistence.headless` | 8 | `PASS 11/11` |
| 5 | `node T/check.cjs --case camp.headless.walls` | 2 | `PASS 1/1`, with the late click and the late key |
| 6 | `node T/check.cjs --case campaign.solo.rally --review .local/temp/persistence-review.json` | 2 | `PASS 1/1`, 13 pictures |
| 7 | `node T/check.cjs --group persistence.solo --review .local/temp/persistence-review.json` | 7 | `PASS 4/4`. One window is 1920x1080 |
| 8 | `node T/check.cjs --group persistence.lan --review .local/temp/persistence-review.json` | 3 | `PASS 3/3` |
| 9 | The same with `survivors.solo`, `survivors.lan`, `camp.solo`, `camp.lan`, `campaign.solo`, `campaign.lan` | 25 | every row passes |
| 10 | `node T/check.cjs --group persistence.inspection.data --review ...`, then `persistence.inspection.audio` | 17 and 22 | 15 and 14 rows pass |
| 11 | All of it in one call: `node T/check.cjs --phase-end --phase 9 --review .local/temp/persistence-review.json` | 280 | 278 rows selected, 118 omitted. Every row passes. The status is `needs_review` and the exit code is 1, because `asset-pipeline.rendered.hub-navigation` has four judgements for a person |

The minutes of the steps 4, 5 and 7 to 9 are sums of the groups with about 1.5 min for the build. These calls did not run in exactly this form.

Each run writes its report to `.local/runs/game-tests/<invocation>/summary.json`, with its pictures beside it. The numbers of this page come from these reports. They are deleted when the work on the phase ends.

**The one red row before:** `node src/godot-game/tools/verification/check.cjs --case runner.process.timeout` checks the repair of `verification.runner`.

**By hand, for the creator:** both checks under "Manual-Only Verifications" in [09-VALIDATION](09-VALIDATION.md).
