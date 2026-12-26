# Phase 8 rendered and phase-end evidence

This page holds the runs at the end of phase 8 on the Windows development PC. Every game window has 1280×720, and there is no virtual machine. The page only grows: each run stands here as it happened, and a failed run stays in the record.

## Current status

**The checks before the windows are complete (2026-12-26): each of the 75 rows has a pass on the reviewed code.** Five of them failed first. One had a fault in its script; it is repaired and reviewed. Four failed by a time limit while another session loaded the PC, and passed alone later. The review is closed: round 9 is clean on `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. Then all 85 rows with a window ran once: 83 passed at once, one passed when it was repeated alone, and one had a fault in its script. The pictures showed faults that no judge caught. Packages 16 to 20 repaired all of this, and rounds 10 to 19 reviewed it; round 19 is clean on `e50653d3`.

**The runs are finished (2026-12-26): 183 of 184 rows have a pass, but not on one commit.** After the last repair the creator decided that only the failed rows and the rows of the repaired places run again. That short run passed on `fd93aa4e`: 16 of 16 rows, 3 of them with a window. The other rows keep an older pass; [Final run](#final-run) names the commit of each. `verification.rules` (about 80 minutes) has no complete run in this phase and is open. The creator's review of pictures and sounds is open too.

**Added on 2026-12-27:** both points are closed. `verification.rules` ran completely with pull request #44 on the merged game, and the creator accepted the phase. See "Decision of the creator, 2026-12-27: Phase 8 is finished" in [08-DECISIONS](08-DECISIONS.md).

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

### Rows with a window, first pass

All on `420ea24852c0046c314188d4970851150d8e807a` (reviewed revision `9e3b815b`), on 2026-12-26 from 06:38 to 08:37. The other session that shares the desktop had agreed beforehand.

| Run | Rows | ID | Result | Time |
| --- | --- | --- | --- | --- |
| 1 | `campaign.solo.map` | `f08be75d` | 1 of 1 | 91 s |
| 2 | `campaign.inspection` | `ee529da2` | 11 of 11. A first start (`5d344f33`) was refused before a window opened: `EVIDENCE_SOURCE_DRIFT`, one driver file had other line ends on disk than in the commit | 14.5 min |
| 3 | `campaign.solo` | `5e347262` | 6 of 6 | 445 s |
| 4 | `campaign.lan` | `10790e6e` | 3 of 3 | 410 s |
| 5 | `camp.solo` | `8a3e9e14` | **7 of 8**, red: `camp.solo.repairs` | 314 s |
| 6 | `camp.lan`, `survivors.solo`, `survivors.lan` | `1a1f52a4` | 12 of 12 | 260 s |
| 7 | `camp.inspection` | `db1b4a14` | 6 of 6 | 584 s |
| 8 | `gameplay-checks.rendered`, `lan-checks.rendered`, hub | `cbbe57c1` | **19 of 20**, red: `asset-pipeline.rendered.hub-navigation` | 786 s |
| 8, repeat | hub alone | `ea708824` | 1 of 1, 15 of 15 stations | 227 s |
| 9 | `survivors.inspection` in three calls | `697ccf1a`, `c2e93e49`, `449cffaa` | 4 of 4, 6 of 6, 8 of 8 | 1,186, 461 and 687 s |
| Measurement | `campaign.solo.night` with fast frames, no credit | `7238167b` | 1 of 1 | 190 s |

- `camp.solo.repairs`, `CAMP_WAIT arrow impact on right.wall.1`: fault of the script, older than this phase. It asked for the next arrow after 1,084 ms; the bow needs 1,200 ms; it did not read the refusal.
- `hub-navigation`, `RENDERED_HELPER_DEADLINE`: the 180 s of the row also held the copy, the import and the build (96 s), and other programs worked beside it. The repeat needed 168.5 s, so the limit was too narrow in any case.

**What the pictures showed, although the rows passed.** Two agents looked at them, the second one at full size: the hint and the player list lay behind portals and trees; a portal broke with a jump, and its stones lay in the earth; the burst of a bloater flew into the earth; the banner of the rally stood behind a tree; the prompt counted the warriors of a returning squad wrongly and said "1 archers"; sun and moon stood in front of the clouds; the hint broke between a key and its action; a name label shone through the open map; a label stood without a body for a moment after joining; messages of the hub covered its title. Older faults that `dev` has too are filed as #52 and #53 (U-112), and that a dropped item has no picture in the world as #55.

### Second pass, declared before it starts

| Point | Value |
| --- | --- |
| Reviewed revision | `c2d1ae82`, clean in round 16. The declaration first named `bc631855`. Before any window opened, the red row below led to two more commits, and the creator merged pull request #54 into `dev`, which came into this branch |
| Base | `origin/dev` at `31d43a0a`, merged on 2026-12-26 |
| Tested commit | The commit that adds this section |
| Rows | The complete selection again, because packages 16 to 20 changed game code that nearly every row draws. It has 183 rows now, 98 without a window and the same 85 with one. New since the first declaration, by changed inputs of the inspection hub: `asset-pipeline.layouts.camp`, `.layouts.map-warnings`, `.world.map`, `.world.effects`, `.world.inspector` and `.world.replacement`. `.content.census` runs too, as plan 08-41 asks |
| Order | `basic.strict-build`, `basic.headless` and the rows of `campaign.headless` about rally, return and defeat; then all 85 rows with a window, the campaign first; then every other row without a window, `verification.rules` last |
| New pictures | The controls page, the pointer at the victory card, the flash of a hit, a portal of the left side from the first hit to the ruin, a damaged portal at night, the refusal in the notice slot |
| Rule for a repeat | As before: once, alone, only for a proved cause in the environment. Both results stay here |

**Before the windows, 2026-12-26 from 12:03.**

| Run | Commit | Rows | Result |
| --- | --- | --- | --- |
| `711fd551` | `a441e86e` | `basic.strict-build` | Passed |
| `187c8e4a` | `a441e86e` | `basic.headless`, `campaign.headless.assault`, `.returns`, `.defeat`, `.lan.orders` | **4 of 5**, red: `campaign.headless.returns`, "the whole squad is well inside" |
| `1c57b55a` | `a441e86e` | `campaign.headless.returns` alone | Passed |
| `b845b9b4` | `9c027374` | The same row with the repair | Passed |
| `26a43db3` | `6bfaa347` | `basic.strict-build` and the same row | 2 of 2 passed |
| `3d1631f8` | `02b4f955` | `basic.strict-build`, `basic.repository` after the merge of `dev` | 2 of 2 passed |
| `d97d572a` | `02b4f955` | `basic.headless`, `campaign.headless.defeat`, `camp.headless.clock`, `survivors.headless.inventory`, `.combat`, `.bow-draw` | 6 of 6 passed |
| `49b7ae34` | `02b4f955` | `asset-pipeline.data.foundation`, `.data.items-combat`, `.text.catalog`, `.text.compatibility` | 4 of 4 passed |

The cause was the script, not the game. It wanted every member of the squad more than 3 u inside the border, but read the places while the squad already walks 3 u/s. Builds of another session ran beside it (gaps between two records up to 275 ms instead of 21 ms), and one member was 0.017 u past that line, 3 u inside the real border.

### Second pass, first start

On `2c02a516` (reviewed revision `c2d1ae82`), 2026-12-26 from 13:03 to 13:20. The other sessions had stopped their work beforehand.

| Run | Rows | ID | Result | Time |
| --- | --- | --- | --- | --- |
| 1 | `campaign.solo.map` | `14cbfdcd` | 1 of 1 | 82 s |
| 3 | `campaign.solo` | `0205b48a` | **5 of 6**, red: `campaign.solo.rally` | 419 s |
| 4 | `campaign.lan` | `fae2e528` | **2 of 3**, red: `campaign.lan.rally` | 382 s |

Both rows ended with `RENDERED_DEADLINE ... rally-returning (its state)`. The cause is the script. Since U-108 the prompt hides the target and the squad while a squad comes back, but both rows still wanted these two texts to fit. The game was right in every recorded draw of that state (72 in solo, 56 and 64 in LAN). The queue stopped before run 5, because the repair changes scripts that all campaign rows use. `b4dc72b2` repairs it: one rule names the lines and their words, and a self-test runs it over real draws of every state. After the repair the rule accepts all these draws.

### Second pass, complete

On `37e2a3a5`, with the reviewed revision `b4dc72b2`, 2026-12-26 from 13:46 to 15:39. All 85 rows ran again: **84 passed**.

| Run | Rows | ID | Result | Time |
| --- | --- | --- | --- | --- |
| 1 | `campaign.solo.map` | `35c7fc35` | 1 of 1 | 87 s |
| 3 | `campaign.solo` | `e1982c2e` | 6 of 6 | 8 min |
| 4 | `campaign.lan` | `b9875db0` | 3 of 3 | 8 min |
| 5 | `camp.solo` | `f1c19dbf` | **7 of 8**, red: `camp.solo.people` | 5 min |
| 6 | `camp.lan`, `survivors.solo`, `survivors.lan` | `08d25cd2` | 12 of 12 | 201 s |
| 8 | `gameplay-checks.rendered`, `lan-checks.rendered`, hub | `428f3b7d` | 20 of 20; the hub row asks for a look at its pictures, as always | 782 s |
| 2 | `campaign.inspection` | `5607b58d` | 11 of 11 | 832 s |
| 7 | `camp.inspection` | `cd6f2168` | 6 of 6 | 584 s |
| 9 | `survivors.inspection` in three calls | `a3dc85e3`, `e10ad5d3`, `8f301678` | 4 of 4, 6 of 6, 8 of 8 | 1,173, 476 and 703 s |
| Measurement | `campaign.solo.night` with fast frames, no credit | `c06a5a39` | 1 of 1 | 194 s |

`camp.solo.people`, "one cue entry for JobAssigned 11": the cause is the script. The game plays a sound of one kind at most once in 100 ms, on purpose. The script gave out two jobs 79 ms apart and wanted two sounds. In the first pass the closest pair was 107 ms apart, so that pass was luck. `0e64e2d3` lets the script wait as the row of the sales does, and `9bdd3667` puts the wait into one helper that the LAN purchase uses too. No game code changed.

**Repeat after the repair.** The commit that adds these lines runs the rows whose scripts changed or use the changed file again: all of `camp.solo` and `camp.lan`. The other 74 rows keep their pass: the campaign rows load the same files, but use none of the changed functions, and the rest does not load them.

## Repairs

| Commit | Change | Test | Review |
| --- | --- | --- | --- |
| `d9beeb79` | `campaign.headless.retaliation` follows the next zombie when an archer kills one before its first step ended. A zombie that comes into view without a step still fails the row. The judge `farSteps` and all limits are unchanged | Three `FollowSteps_...` self-tests in `campaign-drivers.test.cjs` | round 8: R8-L01-01, repaired below |
| `9fc5802a` | The summary of one test in `MenuKeyTests.cs` names the present rule of the focus. Round 7 had suggested it for the next change of code | none, only a comment | round 8: accepted |
| `180e1891` | R8-L01-01: the wait of the same row ends also with a step or with the time, begins at 38 u and counts both sides. `farSteps` names a zombie that comes near without a step | `FollowSteps_...` and `FarSteps_...` self-tests in `campaign-drivers.test.cjs` | round 9: clean |
| `676c4def` | R8-L01-01: `farSteps` allows that several people who come into view at once wait some frames for their figures | `FarSteps_SeveralInViewAtOnce_WaitForTheirFigures` | round 9: clean |
| `13e8bb4d` to `9497f3f4` (package 16) | What the first window pass and its pictures showed: the pace of the arrows, layers of hint and player list, destruction of a portal (U-107), rally prompt (U-108, U-111), burst and acid at night (U-109), banner, clouds (U-110), open map, figures of players first, hub messages, limits | Each with its own tests; the commits name them | round 10: seven small findings |
| `2425a055` to `647331ac` (package 17) | New pictures in the window drivers | Self-tests with good and bad samples | round 11: two findings |
| `2af9bb85` to `a78d3d1e` (package 18) | The findings of round 10 and of lane L01 of round 11 (U-113) | Five new or changed tests failed on the old code | round 11: two findings |
| `dc547de7` to `da09c90a` (package 19) | The findings of round 11; the race in `survivors.lan.conflicts`; the stones on the hub page | Self-tests, `Message_NextSquadWithTheAnswer_NeverStarts` | round 12: one finding |
| `bc631855` (package 20) | The clip and the ruin on the hub page | `Clips_OnThePageOfTheHub_HaveThePlaceOfTheGame`; `asset-pipeline.world.effects` red once with the old number of pictures (`69157fab`), then passed (`8e157730`) | round 13: clean |
| `9c027374`, `6bfaa347` | `campaign.headless.returns`: a judge over all records replaces the comparison with one place. The two rally rows with a window call the squad back 3 u outside instead of 0.5 u | `EndedInside_MemberOutsideOrOpenOrder_Violates` | round 14: one finding; round 15: clean |
| `b4dc72b2` | Both rally rows with a window want only the lines of the prompt that show in its state | `PromptFits_EachState_WantsTheLinesThatShow` | round 17: clean |
| `0e64e2d3`, `9bdd3667` | A job and a host recruit wait until the game plays their sound again | `CuesReady_SecondJob_WaitsTheJobAndPaymentCooldown` | round 18: clean, R18-L01-01 repaired |
| `03b7ba9f` to `e50653d3` (package 22) | The UI review of the pictures: a light line around the markers of camp, portals and ruins, the colour of the "!", the words "Ready arrows" | New tests in `MapViewTests` and `campaign-window.test.cjs` | round 19: clean |

The first four repairs change functions of `campaign-headless.cjs` that only this row uses. So the 16 rows that passed in run `69ca23ec` keep their pass.

## Final run

**No single commit has a pass of every row.** The second pass ran all 85 rows with a window on `37e2a3a5`. Then the UI review found three small faults of the screens, and they were repaired. On 2026-12-26 the creator decided that after this repair only the failed rows and the rows of the repaired places run again, because a complete pass takes too long. The decision stands at the end of [08-DECISIONS](08-DECISIONS.md).

For this phase the decision goes before step 8 of the [local testing strategy](../../../docs/workflow/local-testing.md#phase-workflow) and before the part of AC-57 that asks for the entire selection after a repair. So each row counts with its newest pass, and this section says on which commit that was.

### The short run after the last repair

On `fd93aa4ed07115a1eeb68adc2daa64e678ae4190`, reviewed revision `e50653d366d7480f061f4e403869b073f8df50c3` (round 19, clean). Between the two only `.planning/` changed. 2026-12-26, from 16:45 to 17:01, one run after the other:

| Run | Rows | Result | Time |
| --- | --- | --- | --- |
| `e4c049dc` | `campaign.solo.map`, `campaign.solo.portal` | 2 of 2 | 119 s |
| `3999b719` | `campaign.lan.night` | 1 of 1 | 246 s |
| `68991a3d` | `basic.strict-build`, `basic.repository`, `basic.pure` (2,891 tests), `basic.headless` | 4 of 4 | 246 s |
| `b52878e4` | `asset-pipeline.world.map`, `.world.inspector`, `.world.replacement`, `.animation.melee`, `.animation.replacement`, `.animation.bow`, `.animation.work-special`, `.appearance.corpses`, `.appearance.crowds` | 9 of 9 | 289 s |

Before it, right after the repair, `c203f515` ran on `52df7108`: `basic.strict-build`, `basic.repository`, `campaign.headless.exploration` and `camp.headless.clock`, 4 of 4 in 168 s.

Why these rows: the first three show the repaired places, the map markers, the "!" and the words "Ready arrows". The four basic rows check the whole code. The nine content rows are the ones that had no pass yet.

### Newest pass of each row

| Commit | Rows with their newest pass there |
| --- | --- |
| `0d65cccf` | 9 |
| `55d53b29` | 50 |
| `9e3b815b` | 1 |
| `2ee4a7f9` | 11 |
| `bc631855` | 1 |
| `a441e86e` | 2 |
| `6bfaa347` | 1 |
| `02b4f955` | 8 |
| `37e2a3a5` | 71 |
| `2bd6bd17` | 11 |
| `52df7108` | 2 |
| `fd93aa4e` | 16 |

| Run | Commit | Rows that count | Red rows of the same run |
| --- | --- | --- | --- |
| `f403a114` | `0d65cccf` | 9 | none |
| `69ca23ec` | `55d53b29` | 11 | 2 |
| `7d1d4824` | `55d53b29` | 11 | 3 |
| `35956adb` | `55d53b29` | 4 | none |
| `82486bf9` | `55d53b29` | 5 | none |
| `96629e74` | `55d53b29` | 6 | none |
| `814b74a1` | `55d53b29` | 13 | none |
| `5c42ee84` | `9e3b815b` | 1 | none |
| `49365c21` | `2ee4a7f9` | 1 | none |
| `71c9842e` | `2ee4a7f9` | 1 | none |
| `bc2eaed9` | `2ee4a7f9` | 1 | none |
| `9a933c40` | `2ee4a7f9` | 1 | none |
| `268eb7e5` | `2ee4a7f9` | 1 | none |
| `2bd732cb` | `2ee4a7f9` | 6 | none |
| `8e157730` | `bc631855` | 1 | none |
| `187c8e4a` | `a441e86e` | 2 | 1 |
| `26a43db3` | `6bfaa347` | 1 | none |
| `d97d572a` | `02b4f955` | 4 | none |
| `49b7ae34` | `02b4f955` | 4 | none |
| `e1982c2e` | `37e2a3a5` | 5 | none |
| `b9875db0` | `37e2a3a5` | 2 | none |
| `08d25cd2` | `37e2a3a5` | 9 | none |
| `428f3b7d` | `37e2a3a5` | 20 | none |
| `5607b58d` | `37e2a3a5` | 11 | none |
| `cd6f2168` | `37e2a3a5` | 6 | none |
| `a3dc85e3` | `37e2a3a5` | 4 | none |
| `e10ad5d3` | `37e2a3a5` | 6 | none |
| `8f301678` | `37e2a3a5` | 8 | none |
| `abb136b2` | `2bd6bd17` | 8 | none |
| `e51ca692` | `2bd6bd17` | 3 | none |
| `c203f515` | `52df7108` | 2 | none |
| `e4c049dc` | `fd93aa4e` | 2 | none |
| `3999b719` | `fd93aa4e` | 1 | none |
| `68991a3d` | `fd93aa4e` | 4 | none |
| `b52878e4` | `fd93aa4e` | 9 | none |

A run with a red row can still hold valid passes: each row is judged alone. The runs `69ca23ec`, `7d1d4824` and `187c8e4a` are such runs. 24 rows have their newest pass there. The red rows of these runs passed later, in runs of their own.

These runs have no red row, a clean tree and no change of a file while they ran:

Final selected-set run: invocation f403a114-02c8-4ede-a5d8-84ad7ba4d5bd, revision 0d65cccf1a76cf9264f37c01dae9d16b725c9761.
Final selected-set run: invocation 35956adb-4fa5-40f2-8388-534a34413a22, revision 55d53b29a24d596110e43294fcecb0c4e39d3983.
Final selected-set run: invocation 82486bf9-9f7f-4e5b-968f-727cb06091f2, revision 55d53b29a24d596110e43294fcecb0c4e39d3983.
Final selected-set run: invocation 96629e74-4926-4c4a-9552-9612e3d444b6, revision 55d53b29a24d596110e43294fcecb0c4e39d3983.
Final selected-set run: invocation 814b74a1-1f45-421b-9f3e-556b9da73ec7, revision 55d53b29a24d596110e43294fcecb0c4e39d3983.
Final selected-set run: invocation 5c42ee84-c469-4b71-a7fd-57c69906d021, revision 9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d.
Final selected-set run: invocation 49365c21-d884-4072-8269-816380a8db51, revision 2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e.
Final selected-set run: invocation 71c9842e-c289-43ad-a2cb-f6e8ea0e43b8, revision 2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e.
Final selected-set run: invocation bc2eaed9-46f3-4895-be22-9b30a25756bb, revision 2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e.
Final selected-set run: invocation 9a933c40-9064-4b18-a390-afbc02749742, revision 2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e.
Final selected-set run: invocation 268eb7e5-3f87-43c7-bd81-8e6b8dfb9bc1, revision 2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e.
Final selected-set run: invocation 2bd732cb-6dd3-4ad1-8a69-a6ecd9981e76, revision 2ee4a7f9b3bc0c61fdba3e0457779447ca44a17e.
Final selected-set run: invocation 8e157730-c80e-47be-b85e-3cfa3b99202d, revision bc631855b4e9fb8fbe8254bc50c3c64ff57706c0.
Final selected-set run: invocation 26a43db3-5e57-435e-b2f0-8bbca8cc1587, revision 6bfaa34760c2af2e9ba4d9dc2df0baeda72235d0.
Final selected-set run: invocation d97d572a-e251-4887-aa00-17498216ed87, revision 02b4f955479c451782907930b8444bdb6b983a21.
Final selected-set run: invocation 49b7ae34-35c8-4eaf-a0c8-ec59e4e65f23, revision 02b4f955479c451782907930b8444bdb6b983a21.
Final selected-set run: invocation e1982c2e-f9f3-4d25-8583-41014d9c3b93, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation b9875db0-2c93-45de-a5d4-5a57e9286393, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation 08d25cd2-0495-4ea3-9682-16012f3f8165, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation 428f3b7d-c593-468d-9750-caf67d8cebaf, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation 5607b58d-cfaa-49a9-a2c2-0a13c6483fb0, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation cd6f2168-dc25-4580-bec9-8c4b09e1d82b, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation a3dc85e3-8c58-4150-9470-1bfc3cf5e6af, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation e10ad5d3-9bb4-4941-8fa1-e0932b266d36, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation 8f301678-3a23-4e56-9304-1ea0759cee3b, revision 37e2a3a5234802be76bba8965840f8b02b9b3029.
Final selected-set run: invocation abb136b2-6956-49a5-81d4-0f2d6fe23243, revision 2bd6bd173f94f7d4dc8d2c4f10be7bfeb769d8c3.
Final selected-set run: invocation e51ca692-daa4-43f6-871f-b796714a54e4, revision 2bd6bd173f94f7d4dc8d2c4f10be7bfeb769d8c3.
Final selected-set run: invocation c203f515-031f-412b-9b4d-942ad0743550, revision 52df71086cb42903c1dbc65bc47e56be2507ac83.
Final selected-set run: invocation e4c049dc-b8d8-44f8-be3c-6a2589359aa7, revision fd93aa4ed07115a1eeb68adc2daa64e678ae4190.
Final selected-set run: invocation 3999b719-a130-4ef2-b109-7a6378f784d1, revision fd93aa4ed07115a1eeb68adc2daa64e678ae4190.
Final selected-set run: invocation 68991a3d-4d04-47f7-b7d1-7d64cc94ee8b, revision fd93aa4ed07115a1eeb68adc2daa64e678ae4190.
Final selected-set run: invocation b52878e4-b2cd-4acc-8f38-93d1ffa61d83, revision fd93aa4ed07115a1eeb68adc2daa64e678ae4190.

### What has no pass on the last commit

- **`verification.rules` has no pass at all in this phase.** The run takes about 80 minutes. It is left out, because the creator wants a short rerun. That decision speaks of repeats and does not name this row. A second decision of the same day does: the pull request becomes ready without it ("Decision of the creator, 2026-12-26: ready without `verification.rules`" in [08-DECISIONS](08-DECISIONS.md)). It still has no result. Two of its classes ran alone on `55d53b29`: `ArchitectureRuleTests` and `NamespaceRuleTests`, 18 of 18.
- **71 rows without a window** passed last before the repairs of packages 16 to 20 (`0d65cccf`, `55d53b29`, `9e3b815b`, `2ee4a7f9`). After `55d53b29` only one file of the game rules changed: `RallyOffer.cs`, which counts the stationed warriors for the prompt (U-111). The other changes of the game concern drawing, texts and input. `campaign.headless.assault`, `.returns`, `.defeat`, `.exploration` and `.lan.orders` ran again after that change. For the other rows this is a reason to expect a pass, and no proof.
- **9 of these 71 rows** are rows of the content (`0d65cccf`). The content packs changed after them, because texts and hashes changed. `asset-pipeline.text.catalog`, `.text.compatibility`, `.data.foundation` and `.data.items-combat` ran again on `02b4f955`; these nine did not.
- **82 of the 85 rows with a window** passed before the repair of the map markers, the "!" and the words "Ready arrows": 71 on `37e2a3a5` and 11 on `2bd6bd17`. These parts show in nearly every picture of the game. Only `campaign.solo.map`, `campaign.solo.portal` and `campaign.lan.night` ran after it.

## Measurements

The time between two pictures, with and without a crowd. The rows `campaign.solo.night` and `campaign.lan.night` measure it. It is a report and has no pass limit, because the specification sets none. Nothing was tuned for it.

- **Quiet:** about 5 s of the evening, no zombie in view.
- **Crowd:** 10 s of the second night, at least three zombies in view in every picture.
- **Fast frames:** the same row once more with `KZ_CAMPAIGN_FAST_FRAMES=1`. It only measures and gives no row a pass.
- `Built`, `Animated`, `Settled` and `Pooled` count drawn figures in the picture with the most zombies. They hold survivors and dead bodies too, not only zombies.

### Result, solo on `37e2a3a5` and LAN on `fd93aa4e`

This is the newest measurement of each line. Runs `e1982c2e` (solo) and `c06a5a39` (fast frames) on `37e2a3a5`, and `3999b719` (host and guest) on `fd93aa4e`, all on 2026-12-26. The tree was clean and did not change during the runs. The LAN run holds the light line of the map markers and the new colours (UI-01, UI-03, UI-04); the solo runs do not. `campaign.solo.night` did not run again, because the creator chose a short rerun; see "Final run".

| Where | Pictures | Median ms | p95 ms | Slowest ms | Zombies in view | `Built` | `Animated` | `Settled` | `Pooled` |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Solo, quiet | 288 | 17.2 | 20.2 | 29.3 | 0 | 9 | 9 | 0 | 13 |
| Solo, crowd | 392 | 25.1 | 30.7 | 35.2 | 14 | 39 | 25 | 14 | 12 |
| Solo, fast frames, quiet | 367 | 13.5 | 16.8 | 23.7 | 0 | 9 | 9 | 0 | 13 |
| Solo, fast frames, crowd | 452 | 21.8 | 27.3 | 82.3 | 15 | 38 | 25 | 13 | 13 |
| Host, quiet | 242 | 20.2 | 25.3 | 46.9 | 0 | 13 | 13 | 0 | 12 |
| Host, crowd | 379 | 26.3 | 32.5 | 37.7 | 13 | 38 | 34 | 4 | 12 |
| Guest, quiet | 297 | 16.7 | 20.3 | 29.4 | 0 | 13 | 13 | 0 | 1 |
| Guest, crowd | 477 | 20.7 | 25.4 | 30.6 | 12 (11 drawn) | 38 | 34 | 4 | 12 |

The median with the crowd is higher than in the quiet span by 7.9 ms (solo), 8.3 ms (solo with fast frames), 6.1 ms (host) and 4.0 ms (guest). This difference is the most useful number of the table, because both spans carry the same cost of the test.

**What the numbers contain.** They are not the frame rate of a delivered game:

- a debug build of the game;
- the wait for the display;
- one written record for each picture, with everything that was drawn;
- on the LAN two games at once on one processor and one graphics card.

### Steps of the zombies

`legPace` compares how far the legs of a walking zombie turn with how far it moves. 1.0 is right. Above 1.1 the legs would run too fast, and that would be a fault.

| Solo crowd | Pictures per second | Share without a step | Zombies at 1.5 u/s: number, ratio | Zombies at 2.7 u/s: number, ratio |
| --- | --- | --- | --- | --- |
| Normal | 39.4 | 0.11 % | 20, 1.0009 | 1, 1.0000 |
| Fast frames | 45.3 | 0.00 % | 20, 1.0000 | 1, 1.0000 |

The number counts every zombie that walked in the 10 s, not the zombies of one picture.

**Not measured:** the legs of slow zombies at a high frame rate. The places in the record are rounded to 0.01 u. So a slow zombie, such as the bloater at 1 u/s, may step too fast above about 100 pictures per second. No run came near 100 pictures per second, not even with fast frames.

### Beside the measurement without a window

Plan [08-13](08-13-SUMMARY.md) measured only one call that places the figures, `FoundationAppearanceCrowd.Project`, in an optimized debug build without a window. Median and slowest time in ms, two runs:

| Scene | 60 figures | 120 figures | 300 figures |
| --- | --- | --- | --- |
| All walk | 2.25 / 6.11, 1.81 / 14.41 | 2.80 / 6.34, 3.18 / 6.99 | 5.46 / 13.19, 4.79 / 8.40 |
| All at rest | 0.26 / 10.49, 0.44 / 10.11 | 0.57 / 1.67, 0.60 / 2.23 | 1.86 / 2.41, 1.84 / 2.35 |
| Mixed | 1.93 / 18.37, 2.39 / 9.51 | 3.05 / 6.26, 2.12 / 4.09 | 6.09 / 16.84, 6.27 / 17.55 |
| All strike | 2.63 / 7.49, 1.86 / 14.56 | 5.36 / 21.51, 4.07 / 20.33 | 13.75 / 22.97, 14.06 / 23.52 |

The two tables cannot be compared line by line. This one holds the time of the processor for one part of a picture. The table above holds the whole picture, with the graphics card and the record.

### Earlier passes

| Pass | Solo, quiet | Solo, crowd | Host, crowd | Guest, crowd | Fast frames, crowd |
| --- | --- | --- | --- | --- | --- |
| First pass, `420ea248` (`5e347262`, `10790e6e`, `7238167b`) | 18.2 / 22.5 / 25.9 | 26.6 / 31.8 / 38.3, 16 zombies | 26.3 / 32.6 / 45.5, 14 | 20.7 / 26.6 / 33.4, 14 | 21.0 / 25.8 / 164.7, 17 |
| First start of the second pass, `2c02a516` (`0205b48a`, `fae2e528`) | 17.7 / 21.1 / 36.6 | 24.0 / 29.6 / 51.4, 14 | 27.3 / 33.1 / 38.8, 13 | 21.9 / 27.1 / 32.5, 12 | not run |
| Second pass, LAN, `37e2a3a5` (`b9875db0`) | see above | see above | 27.6 / 35.1 / 66.3, 15 | 22.4 / 28.4 / 61.7, 14 | see above |

Median, p95 and slowest time in ms, then the zombies in view. The medians of the passes lie close together, so the repairs did not make the pictures slower in a way that this measurement can show.

One picture of the first pass took 164.7 ms. 149 ms of it lay after a finished picture and before the next one began. In that gap the test writes its record of about 74 KB. So the drawing of the crowd did not cause it. A pause of the .NET runtime or of Windows was not recorded and is not excluded.

### Cost of a game step

The declaration above asks for the step cost of `retreat-morning` once more on a quiet PC. It was measured on `6aa65dcc` (the code of `e50653d3`), 2026-12-26, 17:13 to 17:14, in a Release build with the constant DEBUG, as in 08-44. The load of the PC before the two runs was 0 to 12 % and 1 to 39 %. Another session built and tested until about 17:12 and again at 17:14, so the PC was not surely quiet. Load can only make a step slower, so the values are an upper limit. `CampaignCostTests` passed with 47 of 47 tests in both runs.

| Scene | Median, run 1 | Median, run 2 | Slowest step, run 1 and 2 |
| --- | --- | --- | --- |
| `night` | 1.98 ms | 1.95 ms | 2.78 and 2.75 ms |
| `morning` | 3.14 ms | 3.59 ms | 4.90 and 5.73 ms |
| `squad-morning` | 8.45 ms | 9.88 ms | 21.05 and 31.95 ms |
| `night-corpses` | 2.73 ms | 2.98 ms | 3.94 and 3.67 ms |
| `retreat-morning` | 8.42 ms | 8.74 ms | 21.48 and 30.59 ms |
| `siege-night` | 5.60 ms | 5.82 ms | 37.07 and 28.84 ms |
| `siege-day` | 9.15 ms | 8.93 ms | 34.95 and 30.26 ms |

**The target, a median of at most 16 ms (U-09), is met on the final code.** The digests of all scenes are equal in both runs; the list is in [08-REVIEW](08-REVIEW.md#present-digests).

The five headless rows named beside it did not run again on a quiet PC. Each passed within its limit in its newest run.

### Limits of this measurement

- **Never more than 17 zombies were in view at once.** The plan wanted a look at 20. A larger crowd in a window is not measured.
- One PC, Windows, windows of 1280×720, at most two players.
- Four players at once belong to Phase 11.

## Judgements by an agent; the creator's review is open

An agent looked at the pictures below. No person has judged them yet. "Good" means that the agent found no fault against the [UI contract](08-UI-SPEC.md). The complete list of remarks, also about taste, is in [08-UI-REVIEW](08-UI-REVIEW.md).

**Which pictures.** They come from the second pass on `37e2a3a5`: `35c7fc35` (map), `e1982c2e` (solo), `b9875db0` (LAN), `08d25cd2` (LAN of the camp and survivors) and `57688b07` (inspection hub). Two come from the repeat `abb136b2` (camp) on `2bd6bd17`. A name such as `night-crowd-3` is the picture `draw-campaign-night-crowd-3.png` of that run; the pictures of the older rows begin with `draw-` only.

**Repaired after these pictures:** the weak map markers, the colour of the "!" in the night warning, and the words "Ready arrows" while no bow is held (UI-01, UI-03, UI-04 of the UI review). The pictures of the short run on `fd93aa4e` show all three again. `e4c049dc` is the solo run, `3999b719` the LAN run:

| Repair | Pictures | What is seen | Result |
| --- | --- | --- | --- |
| UI-01, map | `e4c049dc` `map-open-3`; `3999b719` host `lan-map-3` | A light line closes the outline of the camp and of the portal, on the large map, in its legend and on the strip. The destroyed portal in the legend has the line too, and its broken top stays visible. The portal at the edge of the explored ground is clear on both sides of that edge | Good |
| UI-01, strip | `3999b719` host and guest `night-warning-4` | Two portals and the camp are clear marks, also in the evening. They are easy to tell from walls and players | Good |
| UI-01, a ruin on the strip | `e4c049dc` `portal-ruin-48`, `portal-beyond-49` | In the first picture the token of the player covers the ruin. In the second the left end of the ruin with its light line looks out beside the token | **No picture shows a whole ruin on the strip.** `Outline_PackedPicture_ClosesEveryEdge` proves the line of the ruin, and the large picture in the legend shows it |
| UI-03 | `3999b719` host and guest `night-warning-4` | The "!" has the same warm colour as "Night is close" beside it | Good |
| UI-04 | All pictures above | "Ready arrows" is grey and quiet, but can be read. The box behind it is darker than the others | Good |

The other judgements below were made before these repairs. Nothing else looked different in the seven pictures of the short run that were opened at full size.

### The 13 rendered checks

| # | Check | Pictures | What is seen | Result |
| --- | --- | --- | --- | --- |
| 1 | The strip is readable, also under the damage tint, and hidden under a full screen | `35c7fc35` `map-open-3`; `e1982c2e` `defeat-tint-78`, `victory-bag-67`, `victory-camp-68` | Player marker and digit are clear, also with the red edge over the lower half of the strip. The strip is gone under the inventory and the camp window. Camp, portal and ruin were weak on the green ground | Good for players, walls and borders. Markers of camp, portal and ruin: UI-01, repaired and seen again |
| 2 | Real height of the player list | `b9875db0` host `lan-together-1`, `lan-map-3` | Three lines, lower edge at y 80. It touches neither the clock nor the hint | Good for two players. Four players: Phase 11 |
| 3 | The prompt on the ground, with loot and work near it, and its form of 120 px | `e1982c2e` `rally-no-target-51`, `rally-not-ready-52`, `rally-returning-57`; `b9875db0` guest `lan-rally-refused-9` | The panel lies below the feet. With a message it grows upward and covers the feet only. The sign "Upgrading" at the wall stays free. One item lies on the ground there, but the game draws no picture for a dropped item, so nothing of it can be seen | Good. The missing picture of a dropped item is older than this phase; the text of an issue is written |
| 4 | Night: zombies, arrows, spit and labels are readable | `e1982c2e` `night-crowd-3`, `night-spit-4`, `night-splash-5`, `night-burst-6`, `night-stain-7` | Zombies stand out in front of the hills. Spit, splash and burst are bright green. The name label is clear. The stain is only a thin green line, because dead bodies cover it | Good. The stain is hard to see among bodies |
| 5 | Sun and moon near the edges, and their rim | `35c7fc35` `map-sun-60-4`, `map-sun-300-5`, `map-sun-560-6`; `e1982c2e` `defeat-tint-78`, `rally-not-ready-52`, `night-crowd-3` | The rim is a thin dark line and looks right. Hills, trees and clouds pass in front. At noon the whole sun shows. At 60 s and 560 s trees hide it completely at the place of this row | Good. The text of [08-SCENARIOS](08-SCENARIOS.md) expected a visible sun in all three pictures; its line is corrected |
| 6 | No gap in the background at both ends of the map | `e1982c2e` `victory-end-left-76`, `victory-end-right-77` | Hills and forest reach the edge of the window on both sides | Good |
| 7 | Real widths of bold and large text | `35c7fc35` `map-open-3`; `e1982c2e` `victory-camp-68`, `defeat-79` | No title is cut or touches its neighbour | Good |
| 8 | The victory card above everything else | `e1982c2e` `victory-bag-67`, `victory-camp-68`, `victory-site-70`, `victory-map-69`; `b9875db0` guest `lan-transfer-15`, host `lan-watching-10` | The card lies over inventory, bag, camp window, site panel and map. Each Close button stays free. It stands beside the spectator card and 8 px below the transfer notice. The text of the bag shines through very weakly. The notice names "survivor-07" | Good. Internal ID in the notice: issue #53 |
| 9 | Aim cross and pointer at the card | `e1982c2e` `victory-pointer-beside-65`, `victory-pointer-over-66` | Beside the card the cross shows, over the card it is gone. The row also checks that a click there does not attack and a drag moves nothing | Good |
| 10 | Damage of a portal and the whole destruction | `e1982c2e` `portal-badly-10`, `portal-last-11`, `portal-clip-12` to `-48`, `portal-ruin-49`, `rally-portal-flash-60`, `-beam-61`, `-ruin-63` | The rocks crack and lean. A hit makes them lighter for a moment. At the end they fade into the burst, the beam crosses the view, and a stump with stones stays on the ground, without a jump | Good |
| 11 | The longest normal texts | `e1982c2e` `rally-no-target-51`, `rally-not-ready-52`, `rally-no-money-53`, `night-warning-2`; `b9875db0` guest `lan-rally-refused-9`, `lan-rally-notice-11` | Each reason is whole and says what is missing. The refusal in the notice slot is whole; it covers the lower edge of the stamina bar and the word "Move" for two seconds. The "!" of the warning was cream | Good. The "!": UI-03, repaired and seen again |
| 12 | Wall and tower beside each other on both maps | `35c7fc35` `map-open-3` | Two separate marks on the large map and on the strip | Good |
| 13 | The longer test texts on every new surface | `e1982c2e` `expanded-prompt-4`, `expanded-inventory-6`, and the other five `expanded` pictures | All text wraps and stays whole | Good for one player |

### The three backstops of the contract

| Backstop | Evidence | Result |
| --- | --- | --- |
| No new element covers an older HUD element, a Close button or a tab | The judge `uncovered` accepted every campaign picture; the pictures of checks 1, 3 and 8 agree | Good, with the one known exception of the notice slot in check 11 |
| Several players at one place on the strip | Two players side by side in `b9875db0` host `lan-together-1`. Four players only by `MapViewTests`, without a window | Good for two. A picture with four is planned for Phase 11 |
| The complete longer test catalog | See check 13 | Good for one player |

### Points of the inspection hub

The row `asset-pipeline.rendered.hub-navigation` asks for a look at its pictures. They are in `57688b07`, part of run `428f3b7d`.

| Point | Pictures | What is seen | Result |
| --- | --- | --- | --- |
| P1: show the real source and the open state | `source-details`, `category-6` | The path to the file shows, and the state says that the look and the sound are not accepted yet: 180 of 180 sources ready, 0 of 180 accepted | Good |
| P2: keep the title and look of KingdomZombies | `category-0`, `category-3` | The title is "KingdomZombies - Resource inspection", with the known colours | Good |
| P3: the controls and the shown rules stay true | `category-1` to `category-4` | Each control is there, and no text claims more than the page shows | Good |
| P4: death and blood stay restrained | `death-step`, `death-retired` | One small mark, then nothing. No body part comes off | Good |

### Manual points of the validation plan

The points stand in [08-VALIDATION](08-VALIDATION.md), "Manual-Only Verifications".

| Point | What an agent can say | Open for the creator |
| --- | --- | --- |
| New texts, strip, prompt, cards and maps are readable and fit the look | See the 13 checks. The panels have the frame, the colours and the buttons of the inventory | Whether the look pleases |
| Night, spit, burst, portal damage and destruction look right | See checks 4 and 10. A damaged portal at night is readable in `abb136b2` `night-portal-damaged-26` | Movement: a picture does not show flicker or speed |
| Inventory, camp window and the visual repairs of #40 still look right | The spectator card keeps its text free of its buttons (`abb136b2` `danger-spectator-29`). The transfer notice stands 8 px below the hint (`08d25cd2` `life-transfer-22`). Survivors stand in front of rocks (`defeat-tint-78`). The other pictures of these rows show no fault | Whether the look pleases |
| New sounds fit in volume and character | Only which sound plays and when; see below. **No agent heard a sound** | Volume, character, and how they fit together |
| The pace feels right | Numbers only: the squad for the first portal costs 25 money. A side has eight ready warriors at about 15 warriors in the camp. In every run that was looked at, the first squad won and lost its four melee warriors | Whether that feels right. Numbers change in a later task |

### Sounds

From the records of `e1982c2e` (solo) and `b9875db0` (host and guest). The time is the time of the run.

| Moment | Sound | When |
| --- | --- | --- |
| Night begins, day begins | Signals for nightfall and dawn | About 600 s, 900 s and 1,500 s |
| Night begins | The music changes to the music of the night | 601 s |
| The wave of the second night has begun | The music changes to danger | 1,522 s |
| A spitter spits, the spit lands | `spit.release` 29 times, `spit.hit` 27 times in the solo night | From 1,554 s |
| A bloater bursts | `zombie.burst` once | 1,617 s |
| An arrow or a club hits the portal | A metal hit | 50 s, 146 s |
| A portal falls | `portal.destroy.permanent-destruction` once | 147 s, one second after the last blow |
| Victory | `outcome.victory` once | On host and guest at the same time |
| Defeat | `outcome.defeat` once | On host and guest at the same time |
| A new run after the defeat | No sound of the old run goes on | — |

**Not heard in a window row:** the blow of a zombie on a wall or on a building. None happened within hearing in the four runs that were read. `CharacterSoundTests` and `CampaignSoundTests` prove these sounds without a window.

There is no own sound for a wave of revenge, for sending or recalling a squad, and for a portal that lets zombies out. That is a decision and no gap.

### What no picture shows

- Four players: list, markers and name labels (Phase 11).
- The longer test texts on the LAN, on the spectator card and on the site panel.
- Other window sizes, and Linux.
- Movement, speed and sound.

## How to reproduce

Run every command from the root of a checkout of this branch, in Git Bash.

### Setup

- Windows, no virtual machine. Tools and versions: [Development setup](../../../docs/workflow/setup.md). `KZ_GODOT` must hold the full path of the Godot executable before each command.
- Before a direct `dotnet` command: `eval "$(node src/godot-game/tools/workspace-paths.cjs --print-env sh)"`. The tools below do this for themselves.
- Free space: at least 20 GiB on the drive of the checkout and 10 GiB on the drive of the user profile. Before `campaign.headless`, `campaign.solo` and `campaign.lan` keep 35 GB free.
- Start only one `check.cjs` at a time in a checkout. Two of them lock each other's build output.
- Nothing else should load the PC. This matters most for `campaign.lan.night`, `basic.pure`, `verification.rules` and the content rows.

### Review file

A row with a window starts only with the file `.local/temp/campaign-review.json`. Git ignores it.

| Field | Value |
| --- | --- |
| `revision` | The full ID of `HEAD` |
| `reviewedRevision` | The full ID of the last reviewed commit |
| `reviewer` | Who read the code |
| `status` | `clean` |

The tree must be clean. Between the two commits only `.planning/` may differ. This command must print nothing:

```bash
git diff --name-only REVIEWED..HEAD -- . ":(exclude).planning"
```

### Rows without a window

```bash
C="node src/godot-game/tools/game-tests/check.cjs"
$C --pr                                                      # 4 rows, about 5 minutes
$C --group campaign.headless                                 # 18 rows, about 24 minutes, 9 GB of records
$C --group camp.headless                                     # 15 rows, about 11 minutes
$C --group survivors.headless                                # 7 rows, about 3 minutes
$C --case survivors.packaged                                 # 1 row, about 4 minutes
$C --case gameplay-checks.core.authority,gameplay-checks.core.input,gameplay-checks.core.lifecycle,gameplay-checks.runner.integrity,gameplay-checks.runner.processes,gameplay-checks.runner.repeatability
$C --case lan-checks.core.authority,lan-checks.core.admission,lan-checks.core.ordering,lan-checks.core.protocol,lan-checks.core.lifecycle,lan-checks.core.input,lan-checks.adapters.discovery,lan-checks.adapters.profiles,lan-checks.adapters.substitutions,lan-checks.network.tracer,lan-checks.network.four-peer,lan-checks.network.lifecycle,lan-checks.network.idle-poll,lan-checks.network.discovery-profile,lan-checks.runner.tracer,lan-checks.runner.timing,lan-checks.runner.integrity,lan-checks.runner.processes,lan-checks.runner.repeatability
A=asset-pipeline
$C --case $A.layouts.camp,$A.layouts.map-warnings,$A.animation.melee,$A.animation.replacement,$A.animation.bow,$A.animation.work-special,$A.appearance.corpses,$A.appearance.crowds,$A.data.foundation,$A.data.items-combat,$A.data.economy,$A.data.world,$A.data.zombies,$A.data.remaining,$A.text.catalog,$A.text.compatibility,$A.text.support-catalog,$A.text.support-native,$A.world.map,$A.world.effects,$A.world.inspector,$A.world.replacement,$A.content.census   # about 15 minutes
$C --case verification.engine,verification.runner,verification.pins,verification.docs,verification.state   # about 12 minutes
$C --case verification.rules                                 # 1 row, about 80 minutes
```

`asset-pipeline.content.census` is one row more than the selection asks for. Plan 08-41 wants it.

Quick checks without a build:

```bash
node src/godot-game/tools/verification/asset-bindings.cjs --check    # valid=180
node src/godot-game/tools/game-tests/edge-check.cjs 06               # 132
node src/godot-game/tools/game-tests/edge-check.cjs 07               # 168
node src/godot-game/tools/game-tests/edge-check.cjs 08               # 164
```

### Rows with a window

All 85 rows take about 110 minutes. The desktop belongs to the test during this time:

- one monitor with at least 2,700×1,780 free pixels; each game window has 1280×720;
- every other window is minimized, and none may come to the front;
- nobody uses the mouse or the keyboard, and the PC is not locked.

```bash
C="node src/godot-game/tools/game-tests/check.cjs"
R="--review .local/temp/campaign-review.json"
W=asset-pipeline.UIH.WORLD-ITEM-PREVIEW U=asset-pipeline.UIH.UI-FIXTURE-PREVIEW
S=campaign.solo L=lan-checks.rendered G=gameplay-checks.rendered F=asset-pipeline.UIH.UI-FORMS-CONTROLS
P=asset-pipeline.UIH.CHARACTER-PREVIEW K=asset-pipeline.UIH.UI-COLLECTIONS H=asset-pipeline.heldout

$C --case $S.map $R                                                          # Run 1: 1 row, 2 minutes
$C --case $S.night,$S.portal,$S.rally,$S.victory,$S.defeat,$S.expanded $R    # Run 3: 6 rows, 8 minutes
$C --group campaign.lan $R                                                   # Run 4: 3 rows, 8 minutes
$C --group camp.solo $R                                                      # Run 5: 8 rows, 5 minutes
$C --case camp.lan.purchase,camp.lan.sales,camp.lan.sites,survivors.solo.world,survivors.solo.movement,survivors.solo.inventory,survivors.solo.stash,survivors.solo.combat,survivors.solo.life,survivors.lan.population,survivors.lan.conflicts,survivors.lan.succession $R   # Run 6: 12 rows, 4 minutes
$C --case $G.tracer,$G.menu,$G.directions,$G.distance,$G.world,$G.lifecycle,$G.focus,$G.quit,$G.resources,$L.entry,$L.browser,$L.join-errors,$L.profiles,$L.moving-join,$L.walkers,$L.focus,$L.guest-lifecycle,$L.host-end,$L.host-loss,asset-pipeline.rendered.hub-navigation $R   # Run 8: 20 rows, 13 minutes
$C --case $W.empty,$W.loading,$W.error,$W.overflow,$W.long-text,$U.empty,$U.loading,$U.error,$U.partial,$U.overflow,$U.long-text $R   # Run 2: 11 rows, 14 minutes
$C --case $F.empty,$F.loading,$F.error,$F.partial,$F.overflow,$F.long-text $R   # Run 7: 6 rows, 10 minutes
$C --case $H.H14,$H.H16,$H.H17,$H.H18 $R                                     # Run 9, part 1: 4 rows, 20 minutes
$C --case $P.empty,$P.loading,$P.error,$P.partial,$P.overflow,$P.long-text $R   # Run 9, part 2: 6 rows, 8 minutes
$C --case $K.empty,$K.loading,$K.error,$K.populated,$K.partial,$K.overflow,$K.zero-one-many,$K.long-text $R   # Run 9, part 3: 8 rows, 12 minutes
KZ_CAMPAIGN_FAST_FRAMES=1 $C --case $S.night $R                              # Measurement, no credit: 3 minutes, up to 4 GB
```

The numbers of the runs are those of [08-SCENARIOS](08-SCENARIOS.md); the campaign comes first, because most changes are there.

### Order after a repair

1. A new commit, and a review of exactly this change.
2. The rows that the repair affects, first those without a window.
3. The complete selection again, by [step 8 of the local testing strategy](../../../docs/workflow/local-testing.md#phase-workflow). For the last repair of this phase the creator chose a shorter way: only the failed rows and the rows of the repaired places.

A failed run stays on this page. Its large files may be deleted by [the cleanup rule](../../../docs/workflow/cleanup.md#during-a-task) when its result is written down.

### Expected result

- Every row that has a pass in "Final run" passes again. The list "Known older failures" is empty.
- `verification.rules` never ran completely in this phase. Its result is not known.
- `asset-pipeline.rendered.hub-navigation` ends with `needs_review`. That is normal: it asks for a look at its pictures.
- The commands above run everything on one commit. This phase did not do that at its end; "Final run" names the commit of each pass.
