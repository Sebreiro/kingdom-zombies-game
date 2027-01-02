---
phase: 09-persistence-and-complete-player-experience
plan: "26"
subsystem: text-catalog
status: complete
tags: [copy, catalog, plural-forms, placeholders, hash-chain, defeat-screen]
requires:
  - phase: 09-02
    provides: the corrected script of the hash chain and the field total 5012
provides: [209 catalog rows of Phase 9, PERSISTENCE_COPY, PERSISTENCE_TYPES, PERSISTENCE_REASON_TYPES, persistenceRows, countedRow, 552 required keys, PersistenceCopyTests, PersistenceCopyTable]
affects: ["plans 05 to 17 take their texts from the catalog", "plan 10 names its reasons after the keys config.reason.*", "plans 18 and 19 add more rows to the same table", "plans 25, 18 and 22 repeat the hash chain"]
tech-stack:
  added: []
  patterns: [a table of texts has its own source and its own kinds, a test table is written from the contract and compared with the rows of that source]
key-files:
  created:
    - src/godot-game/tests/verification/PersistenceCopyTests.cs
    - src/godot-game/tests/verification/PersistenceCopyTable.cs
  modified:
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - src/godot-game/game/content/text/en.json
    - src/godot-game/game/content/text/expanded.json
    - src/godot-game/game/content/packs/text-data.json
    - src/godot-game/game/content/packs/compatibility.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/game/foundation/camp/FoundationCampCopy.cs
    - src/godot-game/tests/scenarios/campaign-window/draws.json
    - src/godot-game/tests/verification/CampCopyTests.cs
    - src/godot-game/tests/verification/CampaignHudTests.cs
    - src/godot-game/tests/verification/OutcomeCardTests.cs
key-decisions:
  - "09-26: the limits in config.reason.* are texts, because some limits of the files are negative and the reader refuses a negative number"
  - "09-26: the test table of the 209 texts has its own file, because one file would pass the limit of 500 lines"
requirements-completed: []
coverage:
  - id: D1
    description: "Every text of the Copywriting Contract is in both catalogs with its exact words, and the reader of the game can format it"
    requirement: UX-07
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/PersistenceCopyTests.cs#Catalog_EveryKeyOfThePhase_RendersTheApprovedText"
        status: pass
      - kind: other
        ref: "scratch comparison of the contract tables with en.json: 219 lines, 212 keys, no difference"
        status: pass
    human_judgment: false
  - id: D2
    description: "UI 37: seven counted texts are right for 0, 1 and 3"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/PersistenceCopyTests.cs#Phase09_UI37_OneAndMany_HaveTheirOwnForm"
        status: pass
    human_judgment: false
  - id: D3
    description: "The defeat screen names loading a save"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/OutcomeCardTests.cs#Defeat_EachCause_HasItsLine"
        status: pass
    human_judgment: false
  - id: D4
    description: "Names with braces stay as typed, and a negative limit is shown"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/PersistenceCopyTests.cs#Format_NameWithBraces_StaysAsTyped"
        status: pass
      - kind: unit
        ref: "src/godot-game/tests/verification/PersistenceCopyTests.cs#Format_NegativeLimit_IsShown"
        status: pass
    human_judgment: false
  - id: D5
    description: "The game refuses a catalog without a new text, and all stored hashes fit"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/CampCopyTests.cs#Parse_MissingCampRow_RejectsTheCatalog"
        status: pass
      - kind: other
        ref: "asset-bindings.cjs --check: PASS asset-bindings valid=180"
        status: pass
    human_judgment: false
metrics:
  duration: about 20min
  completed: 2026-12-29
actuals:
  tokens: 96000
  tasks: 3
  commits: 4
plan_head_before: 40c393a6b3eff8d7f3b600faf1c7e8bc19810ed2
plan_head_after: 2374639eacbb99421da873dca489321979d03ba6
---

# Phase 9 Plan 26: Texts of the new screens Summary

**All 209 new texts of Phase 9 are in both catalogs with their value kinds and forms for one, and the game refuses a catalog that lacks one of them.**

A player sees one change now. The defeat screen tells the host: "Load a save, start a new run or return to the main menu." The button for loading comes with a later plan. UX-07 stays open until plan 18 moves the texts that still stand in code.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `59039f92` | feat(09-26): add the texts of saving to the catalog |
| 2 | `d4dc32df` | feat(09-26): add the texts of all new screens |
| 3 | `be9f0847` | feat(09-26): require the new texts |
| 3 | `2374639e` | chore(09-26): write the bindings |

Nothing landed on `origin/dev`. I looked before task 1 and before the chain.

## Numbers

| What | Before | After |
| --- | --- | --- |
| Rows in each catalog | 718 | 927 |
| Required keys | 339 | 552 |
| Valid bindings | 180 | 180 |
| Field total | 5,012 | 5,012 |
| SHA-256 of `packs/text-data.json` | `cea239c8c9547d4a03d199d25c9c497ecb8c717a10ea4d4ef7bc63c4a0ff9d07` | `b57c9aef72fae8cd0b1127e9eacff89457deb61a5c2d9abe98b2948d379ce000` |

## Key families

| Family | New keys | Family | New keys |
| --- | --- | --- | --- |
| `menu.main.*` | 10 | `load.*` | 28 |
| `menu.recovery.*` | 3 | `save.*` | 28 |
| `menu.settings.*` | 2 | `exit.*` | 6 |
| `menu.run.address` | 1 | `lan.*` | 10 |
| `menu.leave.*` | 10 | `join.*` | 18 |
| `menu.quit.*` | 3 | `notice.*` | 4 |
| `menu.sound.note` | 1 | `entry.*` | 5 |
| `run-settings.*` | 44 | `spectator.*` | 2 |
| `config.error.*` | 10 | `target.*` | 4 |
| `config.reason.*` | 20 | **Total** | **209** |

**Seven keys beyond the contract:** `config.error.line`, `config.reason.fixed`, `config.reason.entries`, `config.reason.twice`, `config.reason.text`, `config.reason.retired`, `config.reason.large-file`.

**Changed texts:** `campaign.defeat.next` and `campaign.defeat.host-note`. No other old row changed.

## Placeholders and their kinds

Plans 05 to 17 read this. A wrong kind throws `CAMP_COPY_ARGUMENT` when the text is made.

| Placeholder | Where | Kind | Argument |
| --- | --- | --- | --- |
| `run`, `save`, `release`, `hostRelease`, `address`, `status`, `outcome`, `expected`, `value`, `file`, `field`, `name`, `reason` | everywhere | `text` | `CampCopyArgument.Label` |
| `day`, `count`, `version`, `hostVersion` | everywhere | `integer`, 0 or more | `CampCopyArgument.Integer` |
| `minimum`, `maximum`, `current`, `step` | `run-settings.*`, `lan.*` | `nonnegative-number` | `CampCopyArgument.Number` |
| `minimum`, `maximum`, `step` | `config.reason.*` | `text` | `CampCopyArgument.Label` |

**Texts with a form for one:** `load.run.facts`, `load.run.facts-unknown`, `load.delete-run.text`, `join.wait`, `join.timeout`, `target.hint`. `target.nearby` is counted too, but it is equal for one and for many.

A text without a placeholder needs `Text(id)`. A text with one needs `Format(id, ...)` with every placeholder.

## Changed tests

| Test | Change | Reason |
| --- | --- | --- |
| `PersistenceCopyTests` | new, six tests | The texts of this plan |
| `CampaignHudTests` | two English texts | The two defeat texts have new words. The checks are the same |
| `OutcomeCardTests` | the same two texts | As above |
| `campaign-window/draws.json` | the text of `DefeatScreen/Text4` in the long record | As above. Measured with the body font at 16: 1,000 px in a width of 544, so still two lines, and place and size stay |
| `CampCopyTests` | 339 to 552, and a second missing key, `config.error.line` | More keys are required |

## Checks

| Check | Result |
| --- | --- |
| `PersistenceCopyTests`, `CampCopyTests`, `CampaignHudTests`, `OutcomeCardTests`, on the last commit | 79 of 79, 4 s |
| Nine more test runs of classes that read the catalog, tier 1, before the commit of task 3 | 157 of 157, 19 s. Two of the classes are also in the row above |
| `campaign-window.test.cjs`, no window | 180 of 180 |
| `asset-pipeline.text.catalog`, alone, on the last commit | pass, 68 s, 19 controls |
| `basic.repository`, on the last commit | pass, 90 s |
| `basic.strict-build`, on the last commit | pass, 53 s |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| A repeat of `--author` and of the hash script after the last commit | no file changed |
| Scratch comparison of the contract with `en.json` | 219 lines, 212 keys, no difference. No em dash, no internal ID, no "computer" |

**RED and GREEN of task 2.** Eleven tests failed before the change. Nine failed on their own assertion: rows missing or the old defeat text. `Format_NameWithBraces_StaysAsTyped` and `Format_NegativeLimit_IsShown` stopped with `CAMP_COPY_MISSING` for the key they need, which is the planned reason too. The classifier answered `RED_EVIDENCE_OK` for all eleven. After the change all passed.

**Two builds failed on the way**, each on SCR0007 for a comment of 121 characters. Both comments were shortened, and the next build passed.

## Deviations from the plan

- **`docs/content/fields.md` did not change.** The page leaves out the text catalogs, so new texts do not reach it. `--author` wrote the same bytes each time.
- **One more test file.** With all 209 rows the test file had 544 lines. The table stands in `PersistenceCopyTable.cs` now.
- **One more name in the script.** `PERSISTENCE_REASON_TYPES` holds the last row of the kinds table. `READER_KINDS` is the list of four kinds that `buildingRows` had inside; both tables use it now.
- **The classifier ran late.** My first records could not be read, and the change was already written when I saw it. The report of the RED run was untouched, so I built the records again from it.
- **No own commit for the failing tests.** The plan lists one commit for each task.

No decision needed an entry in `09-DECISIONS.md`.

## For later plans

- **Every row with the source `09-UI-SPEC.md` must stand in `PersistenceCopyTable`.** A plan that adds a text to `PERSISTENCE_COPY` adds its row there, raises `NewRows` in `PersistenceCopyTests`, adds the key to `RequiredIds`, raises 552 in `CampCopyTests`, and repeats the chain. This is for plans 18 and 19.
- **A value that ends with a dot swallows a dot behind it.** `Substitute` does this. Reasons with their own dot fit at the end of `save.failed` and similar texts.
- **`run-settings.*` cannot show a negative number.** Only `config.reason.*` can.
- **The hash chain** needed one round. The new base for the next plan is its own first commit, with a new state file.

## Known Stubs

None. The texts wait for their screens; plans 05 to 17 build them.

## Not proven yet

- No screen shows the new texts, so their space on the screen is not proven. The rendered checks of the phase do that.
- `text.compatibility`, `text.support-catalog` and `text.support-native` did not run. The plan gives them to plan 22.
- No game window was opened. The defeat screen with its new text was measured, not looked at.

## Self-Check: PASSED

All files of the front matter exist, and all four commits are ancestors of `HEAD`.
