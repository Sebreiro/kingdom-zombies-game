# Phase 8 rendered and phase-end evidence

This page holds the runs at the end of phase 8 on the Windows development PC. Every game window has 1280×720, and there is no virtual machine. The page only grows: each run stands here as it happened, and a failed run stays in the record.

## Current status

**Declared, not run yet (2026-12-26).** No row of the selection has a result on this page. No game window of this phase has been opened. The first part of the checks without a window comes next, then the rows with a window, then the rest.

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

None yet.

## Repairs

None yet.

## Final run

None yet.

## Measurements

None yet. The frame times with a crowd come from the window rows (part of step 4b). They are a report without a pass limit.

## Judgements

None yet. The title of the filled section is "Judgements by an agent; the creator's review is open".

## How to reproduce

Written at the end of the phase.
