# Phase 8 rendered and phase-end evidence

This page holds the runs at the end of phase 8 on the Windows development PC. Every game window has 1280×720, and there is no virtual machine. The page only grows: each run stands here as it happened, and a failed run stays in the record.

## Current status

**The checks before the windows are complete (2026-12-26): each of the 75 rows has a pass on the reviewed code.** Five of them failed first. One had a fault in its script; it is repaired and reviewed. Four failed by a time limit while another session loaded the PC, and passed alone later. The review is closed: round 9 is clean on `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. The 85 rows with a window and the 17 rows after them have not run yet. No game window of this phase has been opened.

## Declaration

Written and committed before the first run. The commit after it changed only the order of step 4a.

| Point | Value |
| --- | --- |
| Reviewed commit | `115872090f98d36a011a00ff1d1e56d2da4ebf83`, clean in round 7 of [08-REVIEW](08-REVIEW.md) |
| Tested commit of the checks before the windows | The commit that sets the order below. The record of each run names its full ID. Since the reviewed commit only `.planning/` changed |
| Base | `origin/dev` at `cf1eecf0060a292945feb90b9fd57b90cee6e2ad`, fetched on 2026-12-26. It is also the merge base |
| Changed files outside `.planning/` | 561 |
| Selection | `select` of the [catalog](../../../src/godot-game/tools/game-tests/catalog.cjs) with `phase-end`, phase 8 and all files that differ from the base. Printed without running it |

### Selected rows

177 rows: 27 of tier 1, 65 of tier 2 and 85 of tier 3. The 92 rows of tiers 1 and 2 need no window, the 85 rows of tier 3 need one.

| Reason | Rows |
| --- | --- |
| phase baseline | 72 |
| due in this phase | 21 |
| declared input changed | 39 |
| affected by foundation, solo-proof | 6 |
| Critical smoke | 2 |
| affected by foundation, solo-rendered | 8 |
| affected by foundation, lan, lan-proof | 14 |
| affected by foundation, lan, lan-proof, lan-runner | 5 |
| affected by foundation, lan, lan-rendered | 9 |
| affected by inspection, asset-rendered | 1 |

All 39 active rows of owner 8 are selected: 18 without a window (as phase baseline) and 21 with one. The two rows of the Critical smoke set are `gameplay-checks.rendered.tracer` and `lan-checks.rendered.walkers`.

### Step 4a: checks without a window

One `check.cjs` at a time in this worktree. The minutes come from earlier runs of this phase; those with "about" are estimates.

**The order was changed on 2026-12-26 before the first run.** Step 4a has two parts now, one before and one after the rows with a window. The desktop is free of people only at night. The content cases and `verification.rules` need a quiet PC, and at this time another session runs its own checks beside this one. The rows with a window start only when every row of the first part passed and the review is closed. No row was added or taken out.

**Before the windows:**

| Order | Rows | Count | Minutes |
| --- | --- | --- | --- |
| A1 | `--pr`: `basic.strict-build`, `basic.repository`, `basic.pure`, `basic.headless` | 4 | 5 |
| A2 | `campaign.headless` with its LAN rows | 18 | 24 |
| A3 | `camp.headless` with its LAN rows | 15 | 9 |
| A4 | `survivors.headless` and `survivors.packaged` | 8 | 5 |
| A5 | `verification.docs`, `.pins`, `.runner`, `.state`, `.engine` | 5 | about 15 |
| A6 | `gameplay-checks.core` and `gameplay-checks.runner` | 6 | 3 |
| A7 | `lan-checks.core`, `.adapters`, `.network` and `.runner` | 19 | 8 |
| | **Sum** | **75** | **about 70** |

**After the windows, on a quiet PC:**

| Order | Rows | Count | Minutes |
| --- | --- | --- | --- |
| A8 | `verification.rules`, alone | 1 | about 80 |
| A9 | 16 selected content rows: 6 `asset-pipeline.data`, 4 `.text`, 4 `.animation`, 2 `.appearance` | 16 | about 15 |
| | **Sum** | **17** | **about 95** |

Not part of the selection, but asked for by plans 08-40 and 08-41:

- Before the windows: `ArchitectureRuleTests` and `NamespaceRuleTests` once from the built test DLL (about 8 minutes), because `verification.rules`, which holds them, comes late. Also `asset-bindings.cjs --check`, `edge-check.cjs` for 06, 07 and 08 after the strict build, and the self-tests of the drivers and tools.
- After the windows: `asset-pipeline.layouts.camp`, `.layouts.map-warnings` and `.content.census` together with A9. Plan 08-41 wants all 13 content cases, and the selection holds only 10 of them.
- After the windows: the step cost of `retreat-morning` (limit 16 ms), and the time of `defenders`, `archetypes`, `retreat`, `defeat` and `lan.waves` against their allowances where the PC was too busy before. An allowance is at least 1.4 times the slowest pass.

A failure that is only a time limit is repeated once alone, because another session loads the PC. Both results stay on this page. A row that finds the desktop locked by another session runs later.

### Step 4b and step 5: rows with a window

Each run needs a review file for exactly the tested commit and an answer of the other sessions that use this desktop. The commands stand in [08-SCENARIOS](08-SCENARIOS.md), "Window rows for the first run".

| Order | Rows | Count | Step | Minutes |
| --- | --- | --- | --- | --- |
| W1 | `campaign.solo.map` | 1 | 4b, new | 2 |
| W2 | `campaign.inspection` | 11 | 4b, new | 12 |
| W3 | `campaign.solo` without the map, and `campaign.solo.expanded` | 6 | 4b, new | 7 |
| W4 | `campaign.lan` | 3 | 4b, new | 8 |
| W5 | `camp.solo`, first `camp.solo.night` | 8 | 4b, changed | 4 |
| W6 | `camp.lan` (3), `survivors.solo` (6), `survivors.lan` (3) | 12 | 4b, changed screens and changed driver | 3 |
| W7 | `camp.inspection` | 6 | 5 | 7 |
| W8 | `gameplay-checks.rendered` (9), `lan-checks.rendered` (10), `asset-pipeline.rendered.hub-navigation` (1) | 20 | 5 | 10 |
| W9 | `survivors.inspection`, in three calls | 18 | 5 | 47 |
| | **Sum** | **85** | | **about 100** |

`campaign.solo.night` runs once more with `KZ_CAMPAIGN_FAST_FRAMES=1`, only for the measurement. That start gives no credit.

### Omitted rows

180 rows. They get no credit.

| Reason | Rows | Which |
| --- | --- | --- |
| Phase 11 owns the pending procedure | 39 | with the rows for four players and `lan-checks.rendered.timing` |
| Phase 10 owns the pending procedure | 5 | `release.physical-lan`, `release.reference-pc`, `release.endurance`, A-38, A-47 |
| Phase 9 owns the pending procedure | 44 | |
| Phase 8 owns the pending procedure | 14 | A-01, A-02, A-07, A-08, A-09, A-14, A-16, A-17, A-26, A-31, A-32, A-33, A-36, A-37. They are acceptance scenarios of the release and stay planned on purpose; see [08-SCENARIOS](08-SCENARIOS.md), "Ownership" |
| Phase 7 owns the pending procedure | 12 | A-06, A-10, A-11, A-12, A-13, A-15, A-18, A-19, A-20, A-21, A-25, A-29 |
| Phase 6 owns the pending procedure | 4 | A-05, A-22, A-23, A-27 |
| Phase 5 owns the pending procedure | 25 | |
| unaffected and outside the selected smoke or phase scope | 37 | |

### Rule for a pass

The selection passes when every selected row passes on a reviewed commit. A row that fails needs a cause with evidence. No limit is raised to get a pass, and no test is skipped or made weaker. A repeat on the same commit does not erase the first result; both stay on this page.

### Free space

Before each group: at least 20 GiB on the checkout drive and 10 GiB on the user profile drive. For the long groups this phase asks for more: 35 GB before `campaign.headless` and before the night rows, and never less than 25 GB. At the declaration 56.7 GiB and 108.1 GiB are free. Expected writing of step 4a: about 9 GB for `campaign.headless`, about 20 GB of build copies for `verification.rules`, and about 4 GB for the rest. Records of finished runs are compressed, and build copies are deleted by [the cleanup rule](../../../docs/workflow/cleanup.md#during-a-task) between the groups.

## Known older failures

**None.** The baseline of [08-REVIEW](08-REVIEW.md) had one red older row, `gameplay-checks.runner.integrity`. It was green on the base commit, so this phase had broken it; it is repaired (B-01, `8bea977d`). No row has a proof that it was already red on `dev`. So every red row counts as a failure. Nothing is added to this list after the first run starts.

`camp.solo.sales` is no known failure either. A race in the test made it red earlier, and pull request #40 repaired that.

These rows were unsteady once. They have no excuse; the list only helps to find a cause:

| Row | What happened | State |
| --- | --- | --- |
| `camp.headless.lan.orders` | `SUBJECT_TIMEOUT input ack host key` once: the host stood still for 6 s at the start, beside another session. Two repeats passed | If it is red again, find the cause first |
| `basic.headless` | `EBUSY` on `preferences.json` once | Repaired by #40 |
| `survivors.packaged` | Its waits did not follow the order of the game | Repaired in round 3 of the review; no limit changed |
| `asset-pipeline.text.compatibility` | Came near the 60 s limit of one engine part on a busy PC | Runs only on a quiet PC |
| `verification.rules` | No complete valid run in this phase yet. The architecture and namespace rules passed alone on `0d65cccf` | A8 is the first complete run |

## Runs

### Checks before the windows, first pass

All on Windows, 2026-12-26, times of the PC. Commit `55d53b29a24d596110e43294fcecb0c4e39d3983`. Since the reviewed commit `115872090f98d36a011a00ff1d1e56d2da4ebf83` only `.planning/` had changed. Every run had a clean tree and no change during the run.

Another session worked on the same PC the whole time: its own checks at first, and from about 04:21 its tests with game windows. From then on all runs here had a priority below normal, so that they do not disturb those windows.

| Order | Run | Rows | Result | Seconds | End |
| --- | --- | --- | --- | --- | --- |
| A1 `--pr` | `23097b7d-cc36-4dee-a656-513bb6f87aac` | 4 | pass, 4 of 4 | 272 | 04:14 |
| Edge checks 06, 07, 08 after the build | no run folder | — | 132, 168 and 164 | 8 | 04:14 |
| `ArchitectureRuleTests`, `NamespaceRuleTests` | no run folder | — | pass, 18 of 18 tests | 371 | 04:21 |
| A2 `campaign.headless` | `69ca23ec-8536-4219-8bd6-498a6996cb92` | 18 | **fail, 16 of 18** | 1,406 | 04:44 |
| A3 `camp.headless` | `7d1d4824-3733-4e81-9cc6-ae25d61bb1e7` | 15 | **fail, 12 of 15** | 648 | 04:55 |
| A4 `survivors.headless`, without `survivors.packaged` | `35956adb-4fa5-40f2-8388-534a34413a22` | 7 | pass, 7 of 7 | 137 | 04:57 |
| A5 `verification.docs`, `.pins`, `.runner`, `.state`, `.engine` | `82486bf9-9f7f-4e5b-968f-727cb06091f2` | 5 | pass, 5 of 5 | 712 | 05:09 |
| A6 `gameplay-checks` | `96629e74-4926-4c4a-9552-9612e3d444b6` | 6 | pass, 6 of 6 | 76 | 05:10 |
| A7 `lan-checks` without the six rows that need the lock of the desktop | `814b74a1-1f45-421b-9f3e-556b9da73ec7` | 13 | pass, 13 of 13 | 120 | 05:12 |

Before these runs, on `ed67abea`: `asset-bindings.cjs --check` with 180 bindings, 890 self-tests of the drivers and 280 self-tests of the tools, all passed.

**Not run in this pass:** `survivors.packaged`, the five `lan-checks.network` rows and `lan-checks.runner.tracer`. They run when the other session has given the desktop free.

### Failures of the first pass

| Row | Message | Cause | Kind |
| --- | --- | --- | --- |
| `campaign.headless.retaliation` | `CAMPAIGN_RULE farSteps: no zombie without a figure was heard` | An arrow killed the runner `zombie-000004` at 43,842 ms, about 35 u from the player. It had come within 36 u at 43,427 ms, and its first step had not ended yet. The row then watched only 3 s, and the next zombie was still at 44 to 49 u | Script. Repaired, see below |
| `campaign.headless.lan.start` | `SUBJECT_TIMEOUT input ack host fixture-step` | The host stood still for 7.5 s. The three guests, idle in the menu, stood still at the same moments: 2.5 s, then 5.3 s, then about 2 s | Load of the PC |
| `camp.headless.walls` | `SUBJECT_TIMEOUT stand east of left.wall.1` | The game stood still again and again while the player walked, up to 2.6 s each time. One frame moves the game at most about 150 ms, so the walk needed far more real time than its limit allows | Load of the PC |
| `camp.headless.guards` | `SUBJECT_TIMEOUT stand east of left.tower.1` | The same, with pauses of up to 5.3 s | Load of the PC |
| `camp.headless.lan.races` | `SUBJECT_TIMEOUT guest-1 ordinary profile and menu` | The guest stood still for 8.7 s right after its start, the host for up to 3.3 s in the same span | Load of the PC |

The pauses come from the times in the records of each process (`nowMilliseconds` in `frames.ndjson`). All processes of a group paused together, also those that had nothing to do. So the cause is the PC and not the game. The low priority of these runs made it worse. No limit changes. The four rows still have to run once more alone.

### Checks after the repair

Commit `9fc5802a`, below normal priority, beside the same session.

| Rows | Run | Result | Seconds |
| --- | --- | --- | --- |
| `--pr` | `d4cb03c4-9a74-4bb5-961d-920cab7d01f3` | pass, 4 of 4 | 265 |
| `campaign.headless.retaliation` | `8ad30b04-298e-498d-857c-15332b63acdc` | pass, 35.8 s for the row | 108 |
| `campaign.headless.retaliation`, a second time, because its fault came by chance | `1569122d-a9ef-41fb-90f8-a76375b255ec` | pass, 35.6 s for the row | 114 |
| Self-tests of the drivers | no run folder | pass, 893 of 893 | 17 |
| `asset-bindings.cjs --check`; edge checks 06, 07, 08 | no run folder | 180; 132, 168 and 164 | 10 |

### Checks of the second repair

Commit `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`, the commit that round 9 of the review read.

| Rows | Run | Result | Seconds |
| --- | --- | --- | --- |
| `campaign.headless.retaliation` | `50077b86-5bad-4798-b95e-abf74fbfa310` | pass, 35.1 s for the row | 103 |
| `campaign.headless.retaliation`, a second time | `5c42ee84-c469-4b71-a7fd-57c69906d021` | pass, 35.3 s for the row | 105 |
| `basic.strict-build`, `basic.repository` | `ff2f1ba8-b0d2-4859-9925-34641f625a88` | pass, 2 of 2 | 88 |

### Repeats and waiting rows

Commit `2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e`. It differs from the reviewed commit `9e3b815b` only in `.planning/`. Normal priority, one run at a time. The other session ran only light checks below normal priority, and no other session held the lock of the desktop.

| Rows | Run | Result | Seconds |
| --- | --- | --- | --- |
| `campaign.headless.lan.start` | `49365c21-d884-4072-8269-816380a8db51` | pass, 87.1 s for the row | 159 |
| `camp.headless.walls` | `71c9842e-c289-43ad-a2cb-f6e8ea0e43b8` | pass, 33.8 s for the row | 109 |
| `camp.headless.guards` | `bc2eaed9-46f3-4895-be22-9b30a25756bb` | pass, 21.7 s for the row | 98 |
| `camp.headless.lan.races` | `9a933c40-9064-4b18-a390-afbc02749742` | pass, 30.5 s for the row | 105 |
| `survivors.packaged` | `268eb7e5-3f87-43c7-bd81-8e6b8dfb9bc1` | pass, 153.2 s for the row | 204 |
| `lan-checks.network` (5), `lan-checks.runner.tracer` | `2bd732cb-6dd3-4ad1-8a69-a6ecd9981e76` | pass, 6 of 6 | 248 |
| Self-tests of the drivers | no run folder | pass, 897 of 897 | — |
| `asset-bindings.cjs --check`; edge checks 06, 07, 08 | no run folder | 180; 132, 168 and 164 | — |

The first four rows are the repeats of the failures by a time limit. Each ran once and passed. In all four no process stood still for a second or more after its start. In the first pass they stood still for up to 8.7 s. This agrees with the cause above: the load of the PC.

**Which commit counts.** The rows of the first pass ran on `55d53b29`. After it only three files outside `.planning/` changed: the script of `campaign.headless.retaliation`, its self-tests, and one comment in `MenuKeyTests.cs`. After `9e3b815b` none changed. So those rows need no new run. These commands show it:

```bash
git diff --name-only 55d53b29..HEAD -- . ':(exclude).planning'
git diff --name-only 9e3b815b..HEAD -- . ':(exclude).planning'
```

## Repairs

| Commit | Change | Test | Review |
| --- | --- | --- | --- |
| `d9beeb79` | `campaign.headless.retaliation` follows the next zombie when an archer kills one before its first step ended. A zombie that comes into view without a step still fails the row. The judge `farSteps` and all limits are unchanged | Three `FollowSteps_...` self-tests in `campaign-drivers.test.cjs` | round 8: R8-L01-01, repaired below |
| `9fc5802a` | The summary of one test in `MenuKeyTests.cs` names the present rule of the focus. Round 7 had suggested it for the next change of code | none, only a comment | round 8: accepted |
| `180e1891` | R8-L01-01: the wait of the same row ends also with a step or with the time, begins at 38 u and counts both sides. `farSteps` names a zombie that comes near without a step | `FollowSteps_...` and `FarSteps_...` self-tests in `campaign-drivers.test.cjs` | round 9: clean |
| `676c4def` | R8-L01-01: `farSteps` allows that several people who come into view at once wait some frames for their figures | `FarSteps_SeveralInViewAtOnce_WaitForTheirFigures` | round 9: clean |

The repairs change functions of `campaign-headless.cjs` that only this row uses. So the 16 rows that passed in run `69ca23ec` keep their pass.

## Final run

None yet.

## Measurements

None yet. The frame times with a crowd come from the window rows (part of step 4b). They are a report without a pass limit.

## Judgements

None yet. The title of the filled section is "Judgements by an agent; the creator's review is open".

## How to reproduce

Written at the end of the phase.
