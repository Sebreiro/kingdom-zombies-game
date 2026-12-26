---
phase: 08-zombie-campaign-and-outcomes
plan: "05"
subsystem: campaign-text
status: complete
tags: [text, content-gates, hash-chain]
requires: ["08-03"]
provides: ["60 rows campaign.* and 2 rows camp.activity.*", "CAMPAIGN_COPY with singular texts", "CampaignHudTests"]
affects: ["08-09", "08-19", "08-26", "08-27", "08-28", "08-29", "08-30", "the merge of pull request #36"]
tech-stack:
  added: []
  patterns: [a counted text is an object with text and one]
key-files:
  created:
    - src/godot-game/tests/verification/CampaignHudTests.cs
  modified:
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - src/godot-game/game/foundation/camp/FoundationCampCopy.cs
    - src/godot-game/tests/verification/CampCopyTests.cs
    - src/godot-game/game/content/text/en.json
    - src/godot-game/game/content/text/expanded.json
decisions: []
metrics:
  completed: 2026-12-22
actuals:
  tokens: 6500
  tasks: 3
  commits: 4
plan_head_before: 24a178eea2f7b902c962c6408fea58b614a8b3c3
plan_head_after: 29fbd9e73ad9f115c4bbd43e58740b1ad49c37a2
---

# Phase 8 Plan 05: Campaign texts Summary

**All 62 new texts of the UI contract are in the English and in the expanded catalog, four of them with a real singular, and the game refuses a catalog that misses one.**

The token count leaves out the generated files.

## The new text keys

All rows are in `FoundationCampCopy.RequiredIds`. "integer" needs `CampCopyArgument.Integer`, "text" needs `CampCopyArgument.Label`. Every placeholder must be given, and no other.

| Key | Text | Placeholders |
| --- | --- | --- |
| `camp.activity.assault-returning` | Returning from the assault | — |
| `camp.activity.assaulting` | Out with the squad | — |
| `campaign.clock.night-close` | Day {day} · Night is close · Stage {stage} | `day` integer, `stage` integer |
| `campaign.defeat.day` | Day {day} | `day` integer |
| `campaign.defeat.earlier-victory` | Victory on day {day} stays recorded. | `day` integer |
| `campaign.defeat.guest-note` | Only the host can start a new run. | — |
| `campaign.defeat.host-left` | The camp fell on day {day}. The host ended the session. | `day` integer |
| `campaign.defeat.host-note` | Both choices end this session for every player. | — |
| `campaign.defeat.main` | The main building was destroyed. | — |
| `campaign.defeat.next` | Start a new run or return to the main menu. | — |
| `campaign.defeat.survivors` | No living survivors are left. | — |
| `campaign.defeat.title` | The camp has fallen | — |
| `campaign.hud.close-map-first` | Close the map first (M). | — |
| `campaign.map.close` | Close map | — |
| `campaign.map.legend.border` | Camp border | — |
| `campaign.map.legend.camp` | Camp | — |
| `campaign.map.legend.portal` | Portal | — |
| `campaign.map.legend.ruin` | Destroyed portal | — |
| `campaign.map.legend.teammate` | Teammate | — |
| `campaign.map.legend.tower` | Tower | — |
| `campaign.map.legend.unexplored` | Unexplored | — |
| `campaign.map.legend.wall` | Wall | — |
| `campaign.map.legend.you` | You | — |
| `campaign.map.loading` | Loading the map… | — |
| `campaign.map.note` | Only explored places are shown. Zombies never appear on the map. | — |
| `campaign.map.player` | P{slot} · {name} | `name` text, `slot` integer |
| `campaign.map.title` | Camp map | — |
| `campaign.map.unavailable` | Map unavailable. Close it and press M to try again. | — |
| `campaign.map.you` | P{slot} · You | `slot` integer |
| `campaign.portal.name` | Portal {number} ({side}) | `number` integer, `side` text |
| `campaign.rally.blocked.changed` | The offer changed. | — |
| `campaign.rally.blocked.none` | No warriors are ready. A squad needs {needed}. | `needed` integer |
| `campaign.rally.blocked.out` | A squad is already out on this side. | — |
| `campaign.rally.blocked.reach` | You are out of reach. | — |
| `campaign.rally.blocked.ready` | Only {count} of {needed} warriors are ready.<br>one: Only {count} of {needed} warriors is ready. | `count` integer, `needed` integer |
| `campaign.rally.blocked.returning` | The last squad is still returning. | — |
| `campaign.rally.blocked.target` | No known portal on this side. | — |
| `campaign.rally.blocked.unavailable` | The rally point is unavailable. | — |
| `campaign.rally.counts` | Stationed {stationed} · Ready {count} | `count` integer, `stationed` integer |
| `campaign.rally.name` | Rally point ({side}) | `side` text |
| `campaign.rally.next` | Next: {portal} | `portal` text |
| `campaign.rally.next-none` | Next: no known portal | — |
| `campaign.rally.out` | Squad out: {count} warriors<br>one: Squad out: {count} warrior | `count` integer |
| `campaign.rally.recall` | E: Recall squad · free | — |
| `campaign.rally.recall-failed` | Squad not recalled: {reason}. | `reason` text |
| `campaign.rally.recall-late` | The squad is already returning. | — |
| `campaign.rally.recall-wait` | Recall squad · free | — |
| `campaign.rally.recalled` | Squad recalled. {count} warriors are returning.<br>one: Squad recalled. {count} warrior is returning. | `count` integer |
| `campaign.rally.recalling` | Recalling squad… | — |
| `campaign.rally.returning` | Returning · {count} warriors on the way<br>one: Returning · {count} warrior on the way | `count` integer |
| `campaign.rally.send` | E: Send squad · {price} money | `price` integer |
| `campaign.rally.send-blocked` | Send squad · {price} money | `price` integer |
| `campaign.rally.send-failed` | Squad not sent: {reason}. No money was spent. | `reason` text |
| `campaign.rally.sending` | Sending squad… | — |
| `campaign.rally.sent` | Squad sent to {portal}. | `portal` text |
| `campaign.rally.squad` | Squad: {melee} melee · {archers} archers | `archers` integer, `melee` integer |
| `campaign.rally.squad-unarmed` | Squad: {melee} melee · {archers} archers · {unarmed} unarmed | `archers` integer, `melee` integer, `unarmed` integer |
| `campaign.rally.target` | Target: {portal} | `portal` text |
| `campaign.victory.day` | All portals destroyed on day {day}. | `day` integer |
| `campaign.victory.guest-note` | Only the host can continue. You can keep playing. | — |
| `campaign.victory.host-note` | Main menu ends the session for every player. | — |
| `campaign.victory.title` | Victory | — |

- Also required now, with unchanged texts and no placeholders: `outcome.victory`, `outcome.continue`, `outcome.main-menu`, `outcome.new`.
- `{side}` takes `camp.side.left` or `camp.side.right`. `{portal}` takes a formatted `campaign.portal.name`.
- Five rows have `count` and so the forms zero, one and other. The formatter picks the form. `campaign.rally.counts` reads the same in all three.
- Zero ready warriors: the view uses `campaign.rally.blocked.none`, not `.ready`.
- `camp.clock.day` and `camp.clock.night` still hold `{remaining}`. 08-27 changes them.
- The controls line "in code" belongs to 08-09.

## Numbers

| What | Before | After |
| --- | ---: | ---: |
| Rows in each catalog | 522 | 583 |
| Required IDs (pin in `CampCopyTests`, U-18) | 177 | 243 |
| Required IDs with `camp.` (pin in `CampCopyTests`, U-18) | 165 | 167 |
| Size of `en.json` / `expanded.json` in bytes | — | 666,003 / 711,611 |

- One row was removed: `source.2e9b5a0c4e6aeb0891cc` with the text "Victory". Its source binding (a sample in `session-save-outcomes.json`) now stands in `campaign.victory.title`. Nothing in the source, tests or documentation names the old ID.
- Every other delivered row is equal to the start commit, compared field by field.
- A script compared all 62 rows with the tables of the UI contract: no difference.

## How a later plan changes a text

1. Change `CAMPAIGN_COPY` or `CAMP_COPY` in `text-data.cjs`. A text with its own singular is `{text, one}`. A new placeholder needs a type in `TYPES`. The tool refuses a singular with other placeholders, or one without `count`, with `TEXT_PLACEHOLDERS`.
2. A new ID also goes into `RequiredIds` and raises the pins of `CampCopyTests` and the 62 in `CampaignHudTests`.
3. Note the SHA-256 of `packs/text-data.json`. Run `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author`.
4. Replace the old SHA-256 by the new one in `packs/delivery.json` and `packs/compatibility.json`. Commit.
5. Run `asset-bindings.cjs --write` and commit its files alone. Here it changed only `pack-index.json`, because step 4 had already corrected `delivery.json`.

`docs/content/fields.md` did not change: it describes fields, not texts.

## Checks

| Check | Commit | Result |
| --- | --- | --- |
| `asset-bindings.cjs --check` | `29fbd9e7` | PASS, `valid=180` |
| The 13 content cases in one command | `29fbd9e7` | PASS, 13 of 13 in the first run |
| `basic.strict-build`, `basic.repository` | `29fbd9e7` | PASS, 2 of 2 |
| `CampaignHudTests` (5), `CampCopyTests` (10), `CampClockTests`, `CampCoherenceTests`, `CampConvergenceTests` | `29fbd9e7` | 49 passed, 0 failed |
| `camp-drivers.test.cjs` and `catalog.test.cjs` | `29fbd9e7` | 407 passed, 0 failed |

The native children of `text.compatibility` took at most 31.3 s and 14.0 s of their 60 s. In `text.support-native` they took at most 6.8 s and 5.7 s. These times come from the file times of the run.

The tests can fail. Each was red before its rows existed. A plural in the place of a singular, a changed title and a text with "cap" and "defenders" were put into the catalog for a moment, and the matching tests failed.

## Deviations

- The first commit already set the pin of `CampCopyTests` to 178, so that it passes on its own. The whole plan changes two numbers in that class.
- The commits of the first two tasks include `packs/text-data.json`, because `--author` writes it together with the catalogs.
- The test for retired words also covers the two activities.

## Open points

- Section 17.7 of the specification lists the reason "no surviving portal". The UI contract says "No known portal on this side.", so that the prompt never tells about an unexplored portal. This is no contradiction: the prompt of 17.7 also shows the next *known* portal, and an unknown site stays hidden. The text of the contract was taken.
- `FoundationCampCopy` drops a second full stop by itself when a value ends with one and the text goes on with one. A view may therefore pass a reason with its full stop into `{reason}.`.
- The refusal of a wrong singular was checked by hand; no self-test covers it.

No stub and no new security surface was added.

## Self-Check: PASSED
