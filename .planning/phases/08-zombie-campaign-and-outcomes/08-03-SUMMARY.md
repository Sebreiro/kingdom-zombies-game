---
phase: 08-zombie-campaign-and-outcomes
plan: "03"
subsystem: campaign-data
status: complete
tags: [specification, configuration, content-gates, hash-chain]
requires: ["08-01"]
provides: ["specification amendment Zombie campaign rules", "DT-14 and DT-15 without caps and warnings", "documentation of DT-15 in schema/fields-zombies.json", "map key M"]
affects: ["08-04", "08-05", "08-27", "08-41", "the merge of pull request #36"]
tech-stack:
  added: []
  patterns: [gates that refuse retired fields by name, one schema file that documents a table without room]
key-files:
  created: []
  modified:
    - specs/0.1/initial-spec.md
    - specs/0.1/assets-and-resources.md
    - src/godot-game/game/content/config/portals-assaults.json
    - src/godot-game/game/content/config/zombie-progression.json
    - src/godot-game/game/content/schema/fields-zombies.json
    - src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs
    - src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs
decisions:
  - "08-03: the amendment is section 17.7; the gap after 17.4 is intended"
  - "08-03: names in the asset plan stay, because expected-obligations.json repeats them"
metrics:
  completed: 2026-12-22
actuals:
  tokens: 63437
  tasks: 3
  commits: 8
plan_head_before: e4689d6d86406bd7cd73039b909f6c2ba27c4790
plan_head_after: 843819a782ac1a6e441af9aa7a299b9b53243c6c
---

# Phase 8 Plan 03: Campaign data and specification Summary

**The specification, the balance tables, their documentation and their gates now hold the locked campaign rules. No living-zombie cap, retaliation warning or "every surviving portal" rule is left in the data, and the gates refuse the old values.**

The token count leaves out the generated files and the documentation blocks.

## Specification

- The amendment is section **17.7 "Zombie campaign rules"**. The numbers 17.5 and 17.6 are free on purpose: the open pull requests #36 and #38 both use 17.5, and one of them will become 17.6. No test or tool pins the number. The message of commit `8f5a098c` still names 17.5; `b394946f` corrected the number.
- Outside the heading, only the link in `assets-and-resources.md` contains the number, in its anchor. A later change of the number touches the heading and this link.
- At the start and at the end, `origin/dev` was `4ddfe37e` and part of this branch. #36 was open and a draft.

## Data contract

| Table | Final names |
| --- | --- |
| DT-01 `run.json` | `activeZombieCap` removed |
| DT-02 `time.json` | `regularWavesPerSelectedPortalPerNight` 1 |
| DT-03 `survivors.json` | `controls.map` `M` |
| DT-07 `jobs.json` | `army.unavailable`: `not-enough-ready`, `assault-already-on-side`, `squad-returning`, `no-surviving-portal`, `insufficient-carried-money`, `out-of-reach` |
| DT-14 `zombie-progression.json` | `regular.source` `nearest-surviving-portal-of-each-side`; `queues.activeLivingCap`, `includes` and `full` removed; `queues.saved` has `ready-times` in place of `warnings` |
| DT-15 `portals-assaults.json` | `profiles[].activeDefenderCap`, `retaliation.warningTo` and `retaliation.warningSeconds` removed; `defense.delaySeconds` 2, `defense.threatenedPortalDistanceUnits` 16, `defense.threatenedDefenderDistanceUnits` 12; `retaliation.sources` and `regular.source` `nearest-surviving-portal-of-each-side`; `rally.unavailable`: `insufficient-ready-warriors`, `existing-assault-on-side`, `squad-returning`, `no-surviving-portal`, `insufficient-carried-money`, `out-of-reach` |
| DT-17 `presentation.json` | `ui.feedbackWhilePanelOpen`: `damage`, `nightfall`, `disconnection` |
| DT-25 `local-preferences.json` | default of the action `map`: `M` |

A comparison of every value of every table with the start commit shows only these changes. `portals-assaults.json` has 2,896 bytes (before: 99,384).

Field counts, printed by `fields()` of `text-data.cjs` and `semanticUnits()` of `data-campaign.cjs`: all tables 4,708 to **4,703**; zombie tables 577 to **571**; remaining tables 1,278 to **1,277**. The last two are now constants, and the cases compare them with the real count.

## Gate checks, old and new

| Old rule | New rule |
| --- | --- |
| DT-01 cap equals the 300 of section 9.6 | `RETIRED_FIELD`: the two old names of DT-01 and DT-02 may stand neither in the table nor in its documentation |
| First word of the row "Regular waves" is the count | The same, and the row must name the surviving portal nearest to the main building on each side |
| `SHARED_CAP`: cap of DT-14 equals cap of DT-01 | `LIVING_CAP`: no cap field in DT-14 or DT-01 |
| `DEFENDER_RELATIONSHIP`: defender cap at least the wave size | No defender cap, wave size above 0, stages 0, 1, 2 |
| Section 9.5 read with four numbers per row | Read with three; an extra column fails |
| Defender seconds only in the baseline | `defense.delaySeconds` equals "a silent two-second delay" of the amendment |
| Wave source only in the baseline | `WAVE_SOURCE`: one rule for three fields; both old spellings are refused |
| Warnings only in the baseline | `RETIRED_WARNING`: no warning field, no saved warnings |
| Unavailable reasons only in the baseline | `SQUAD_REASONS`: DT-07 and DT-15 compared as six pairs |
| Map key only in two lists | `MAP_KEY`: DT-25 equals DT-03, and DT-03 equals the row of section 13.2 |
| Documentation inside `portals-assaults.json` | `SHARED_DOCUMENTATION` and `DOCUMENT_SIZE`: it stands in `fields-zombies.json`, and the table has at most 65,536 bytes |

## Repeat the chain after a merge

The order below works. Run it again when #36 lands, and never merge a generated file by hand.

1. Merge the sources: specification, tables, `cases/*.cjs`. Save the old SHA-256 of `packs/text-data.json`.
2. Write the documentation with a scratch script. Load each table and delete its `fieldDocumentation` first. Write `JSON.stringify(value, null, 2)` plus a line end.
   - `fields-economy.json`: `makeSchema({jobs, 'food-wildlife'}, text)` of `data-camp.cjs`.
   - `fields-zombies.json`: `makeSchema({zombies, 'zombie-loot', 'zombie-progression', 'portals-assaults'}, text)` of `data-campaign.cjs`.
   - `session-save`, `presentation`, `local-preferences`: `{...table, fieldDocumentation: remainingSchema(name, table, text)}`.
   - `fields-world.json` has its own compact layout: replace only the text and the SHA-256 of a changed section.
   - `fields-foundation.json`: edit the entries directly, with the copies in the parents.
3. Set `sourceSha256` in `fields-foundation.json` and `fields-items-combat.json` to the SHA-256 of the specification. Correct `SOURCE_PINS` in both case modules when a quoted section changed. Correct the total in `text-data.cjs` (three places).
4. `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author` (1.5 s).
5. Replace the old SHA-256 of `packs/text-data.json` in `packs/compatibility.json` and `packs/delivery.json`. No other file outside `pack-index.json` and `text-data.json` holds one of these hashes. With step 3 before step 4, one pass is enough.
6. Commit. `node src/godot-game/tools/verification/asset-bindings.cjs --write` (11 s), then commit its files alone. `--check` prints `valid=180`.
7. The 13 content cases (14 minutes on a busy PC).

## Checks on `843819a7`

| Check | Result |
| --- | --- |
| `asset-bindings.cjs --check` | PASS, `valid=180` |
| The 13 content cases in one command | **12 of 13**. `text.compatibility` failed with `TEXT_NATIVE_INFRASTRUCTURE`: the Godot child reached its limit of 60 s |
| `asset-pipeline.text.compatibility` again, alone, same commit | PASS, the child took 56.3 s |
| `basic.strict-build`, `basic.repository` | PASS, 2 of 2 |
| `CampDefinitionsTests`, `SurvivorsLoadTests` | 15 and 7 passed, 0 failed, unchanged |
| `catalog.test.cjs` | 45 passed |

Eight old values were put back into the tables one at a time. The foundation, zombie or remaining case failed each time and passed after the value was restored.

## Deviations

- **Number of the amendment.** 17.7 in place of the next free number, on instruction of the orchestrator.
- **`text-data.cjs` reads three copies of the field total**, two of them inside the native test. The research names one.
- **DT-14 row of the asset plan** also named caps. It was corrected with the others.
- **Names in the asset plan stay** ("Rally panel", "retaliation warning" in AU-20 and similar), because `expected-obligations.json` repeats them. Only the requirement cells changed.
- **"warnings" stays in the HUD row** of section 13.1 and in UI-12. The locked specification keeps the other critical warnings.
- **A-08** keeps "survivors do not retreat at later dawns", because `REQUIREMENTS.md` quotes and explains these words.
- **Task 1** used 17.5 and the words "a delay of two seconds". Later tasks corrected both, so the specification changed three times.

## Open points

- The native part of `text.compatibility` has little room at high load: 56.3 s of 60 s here. The branch of #36 needed about 30 s in quiet runs and also reached the limit once today. The cause is not proved, but this plan made the packed page smaller. The limit was not changed. The run at the end of the phase needs a quiet PC.
- The threat ranges of 16 u and 12 u (U-06) are in DT-15, but the specification does not name them. U-06 is not a decision of the creator, so the amendment leaves them out.
- The game loader does not refuse the old values yet. 08-04 does that.

No stub and no new security surface was added.

## Self-Check: PASSED
