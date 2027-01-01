# Phase 9 rendered and phase-end evidence

This page holds the window runs and the full pass of phase 9 on the Windows development PC. There is no virtual machine. Every game window has 1280x720, except in the row `persistence.solo.surfaces-large` (1920x1080, U-130). The page only grows: each run stands here as it happened, and a failed run stays in the record.

## Current status

**No window has opened yet.** The declaration below was committed first.

## Declaration

Written and committed on 2027-01-01 before the first window run.

| Point | Value |
| --- | --- |
| Reviewed commit | `e1f75d0ba30ece64eb56e4766e97718bb33ff9e7`, clean in round 8 of [09-REVIEW](09-REVIEW.md) |
| Tested commit | The one that each run names. Since the reviewed commit only `.planning/` changed, as long as "Repairs" is empty |
| Base | `origin/dev` at `eedd6bc716171697a91dbb4d6bccc044840394bf`, fetched on 2027-01-01. It is also the merge base |
| Changed files outside `.planning/` | 786, and 861 with it |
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

One other session builds and tests without a window during these runs (U-175). A row that fails only by load or focus runs once more alone, and both results stay here.

## Runs

None yet.

## Repairs

None yet.

## Open rows

None yet.

## Proof for each requirement

Comes after the full pass.

## Judgements by an agent; the creator's review is open

None yet.

## Measurements

None yet.

## How to reproduce

Comes with the full pass.
