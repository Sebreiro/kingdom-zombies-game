---
phase: 09-persistence-and-complete-player-experience
plan: "25"
subsystem: configuration-content
status: complete
tags: [configuration, documentation, client-files, hash-chain, U-04, U-06, D-06, R11, DATA-01, DATA-02]
requires: ["09-02: session file and hash chain", "09-10: DefinitionFault with its limits", "09-26: texts of the catalog"]
provides: [ConfigurationFieldTests, ConfigurationUnknownFieldTests, ConfigurationRange, ClientFields, RootClientFiles, ShippedFile, ControlDefaults, PresentationSettings, field-notes.json]
affects: ["plan 11 changes nine fields and must add notes for new ones", "plan 16 keeps the one argument of RootScene.Restore", "plan 18 starts the hash chain from here", "plan 22 runs the content rows"]
tech-stack:
  added: []
  patterns: [a field stays only when a reader uses it, documented ranges are measured with the reader of the game, the purposes stand in one notes file and the scripts write the pages]
key-files:
  created:
    - src/godot-game/game/foundation/ClientFields.cs
    - src/godot-game/game/foundation/RootClientFiles.cs
    - src/godot-game/game/foundation/ShippedFile.cs
    - src/godot-game/game/foundation/controls/ControlDefaults.cs
    - src/godot-game/game/foundation/hud/PresentationSettings.cs
    - src/godot-game/tests/verification/ClientFileTests.cs
    - src/godot-game/tests/verification/ConfigurationFieldTests.cs
    - src/godot-game/tests/verification/ConfigurationRange.cs
    - src/godot-game/tests/verification/ConfigurationUnknownFieldTests.cs
    - src/godot-game/tools/asset-pipeline/field-notes.json
    - .planning/phases/09-persistence-and-complete-player-experience/09-25-FIELDS.md
  modified:
    - src/godot-game/game/content/config/*.json (14 files)
    - src/godot-game/game/content/schema/fields-*.json (7 files)
    - src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs
    - src/godot-game/tools/asset-pipeline/cases/data-camp.cjs
    - src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - docs/content/fields.md
decisions:
  - "U-46: the run that the comparison plays"
  - "U-47: a rig test stayed red until the hash chain"
  - "U-48: the main building keeps an empty shape"
  - "U-49: what counts as an effect of a field"
  - "U-50: buildings.json stays the one file that refuses unknown fields"
  - "U-51: the sound limits also hold for the sounds of the camp"
  - "U-52: how a range with a gap or with another field is documented"
requirements-completed: []
metrics:
  duration: about 2 h 5 min from the first to the last commit
  completed: 2026-12-29
actuals:
  tokens: 2439600
  tasks: 4
  commits: 19
plan_head_before: 0ce47de2
plan_head_after: e4bb880f
---

# Phase 9 Plan 25: Configuration files with only true fields Summary

**The 19 configuration files hold only fields that the game uses, two client files set the buttons, the view and the sound limits, and each number has a purpose and the range that the game really accepts.**

The full list of removed fields, the choice for each one and the numbers before and after for each file stand in [09-25-FIELDS.md](09-25-FIELDS.md). `fields()` counted 5012 at the start and counts 3363 now.

## What works now

- **Shared files (tasks 1 and 2).** 12 run files lost the fields without an effect. The loaded values and six run hashes are the same as before. Old saves load (D-06).
- **Client files (task 3).** `presentation.json` (193 bytes) sets the width of the view, the softness of the camera and two sound limits. `local-preferences.json` (969 bytes) sets the shipped volumes and buttons. A wrong value is refused with file and field. The own settings of a player still load and are repaired as before.
- **Documentation (task 4).** Each field has a purpose in plain words, a unit, a default, an allowed value and its relationships in `docs/content/fields.md`. `ConfigurationFieldTests` measures the range of each number of the 17 run files with the reader of the game and compares it with the page. The length of day and night says 1,800 seconds at most (U-04).

`requirements-completed` is empty on purpose. Plans 11, 16 and 23 also have DATA-01 and DATA-02: plan 11 still changes nine fields, and no designer has read the pages yet.

## The hash chain

- SHA-256 of `packs/text-data.json`: `0a5a0195a0a603def03d6b70ed4da609dfa2347a61c82824c61017e808ab5b2b`
- The catalog has **925 rows** (927 before) and 552 required keys. The two missing rows are `binding.aim` and `binding.close-panel-menu`. No other row came, went or changed its text.
- Nothing new was on `origin/dev`, and the specification did not change. So no section pin moved.

**Repeat the chain.** Use the steps and the script of [09-02-SUMMARY.md](09-02-SUMMARY.md), section "Repeat the chain". Three things are new:

1. Purposes and ranges: edit `tools/asset-pipeline/field-notes.json` first. The limits of the four campaign tables and of the session file stay in `campaign-limits.json`. The scripts stop with `FIELD_PURPOSE_MISSING` or `FIELD_RANGE_MISSING` when an entry is not there.
2. Pages: `fieldsFor(name, data, text)` of `data-camp.cjs` makes the fields of `fields-economy.json` and `fields-world.json` (one line for each field), the one of `data-campaign.cjs` those of `fields-zombies.json` and `fields-session.json`. `fields-foundation.json`, `fields-items-combat.json` and `fields-buildings.json` have no generator: set `allowed` with `rangeOf`, add `relatedOf` to `dependencies`, and for the buildings set `meaning` with `purposeOf`, all from `data-foundation.cjs`. `checkNotes` refuses a page that differs.
3. The base commit for the hash script is now the last commit of this plan.

## Content rows for plan 22

Not run here, and possibly touched: the five other `asset-pipeline.data.*` rows as catalog rows (their scripts ran directly), `text.compatibility`, `text.support-catalog`, `text.support-native`, `world.*`, `audio.*`, `animation.bow`, `animation.melee`, `items.*`, `layouts.camp`, `layouts.inventory`, `layouts.legacy-target`, `layouts.identity*`, `content.census`, `hub.*`, `UIH.*`, `rendered.hub-navigation`, `export.*` and `heldout.*`. The selection for all changed files names 229 rows.

## Changed tests, and why

The table of tasks 1 and 2 stands in 09-25-FIELDS.md. Tasks 3 and 4 changed these:

| Test | Change |
| --- | --- |
| `ClientFileTests` | new: values of both client files, wrong values, the packaged files |
| `ConfigurationUnknownFieldTests` | new, the lasting test for D-06: a run file with an unknown field still loads, for 16 files. `buildings.json` is the exception (U-50) |
| `ConfigurationFieldTests` | the effect and documentation tests also take the two client files; new `Fields_NumberRange_IsTheRangeOfTheGame` for the 17 run files |
| `CampCoherenceTests` | a leftover comment is gone |
| `survivors-drivers.test.cjs` | reads the width of the view from `presentation.json` |
| `data-foundation.cjs`, controls `invalid-cap` and `invalid-stacks` | refused with `BOUNDS` now, because the true range already excludes them. Two new controls, `cap-below-start` and `stack-above-item`, hold the relationship alone |

**RED and GREEN.** Task 3: 44 tests of `ClientFileTests` failed before the change (one passed by chance); I stopped the hanging run myself. After it 65 of 65 passed with the D-06 class. Task 4: 16 of 17 range cases failed with 1140 wrong ranges; all 17 pass now. Later the test also got the check for whole numbers.

## Twenty purposes compared with the readers

The first ten, taken at random from ten files: `buildings /sites/*`, `portals-assaults /regular/source`, `structures /settings/futurePrices`, `food-wildlife /wildlife/livingCap`, `jobs /money/combineAccessibleStacks`, `zombie-progression /variantOrder/*`, `presentation /camera/smoothingSeconds`, `local-preferences /bindings/*`, `session-save /hostSettings/dayMinutes/minimum`, `zombies /bloater/lifetimeSeconds`.

**One of the ten was false.** `futurePrices` said that a saved run takes new prices. Since section 17.14 a run keeps its own numbers, and this rule is only for saves of an older format. All five texts of `/settings` are corrected. After that I read the purposes of all numbers and all but the shortest other ones once more, and took ten new ones at random, without the shortest: `buildings /tiers/*/workerSeconds`, `food-wildlife /gathering/secondsPerItem`, `jobs /safety/enemyClearanceUnits`, `local-preferences /audio/musicPercent`, `towers /intrinsic/recruits`, `zombies /bloater/cosmetic`, `zombie-progression /stages`, `map-sites /plants`, `portals-assaults /blocking/destroyed`, `presentation /audio/gameplayConcurrentLimit`. These ten are true.

## Checks

| Check | Result |
| --- | --- |
| `basic.strict-build`, after the last code change | pass, 58 s |
| 38 test classes: all of the four tasks and nine more | 711 of 711, none skipped, 55 s |
| Six data scripts, after the last change of a page | 6 of 6 PASS |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| Stored pairs of path and hash | 225 pairs, 0 stale |
| Second run of the hash script and of `--author` | no file changed |
| Purposes | 3363 fields, 0 with a generated text |
| Configuration files above 65,536 bytes | none |
| Impact of `field-notes.json` | selects the six `asset-pipeline.data.*` rows |
| `asset-pipeline.text.catalog` | pass, 94 s |
| `asset-pipeline.data.remaining` | pass, 66 s |
| `survivors.headless.start` | pass, 73 s |
| `character-rig/generate.test.cjs` and `building-art/generate.test.cjs` | 32 of 32. The red test of U-47 is green |
| `basic.repository` | first **fail**: my new row in `tools/README.md` had a link to a folder. After the repair pass, 86 s |

## Deviations from the plan

1. **[Rule 3] Files outside of `files_modified`.** `ClientFields.cs` (the shared reader of both client files), `CampAudioPlayer.cs` and `FoundationCampAudio.cs` (U-51), `ConfigurationUnknownFieldTests.cs` and `CampCoherenceTests.cs` (the two small repairs), `ConfigurationRange.cs` (the measuring part of the range test), `survivors-drivers.test.cjs`. The ones of tasks 1 and 2 stand in 09-25-FIELDS.md.
2. **[Rule 2] A check for the page of the buildings.** The plan left it to the C# tests. `data-foundation.cjs` compares its ranges, relationships and purposes with the notes too.
3. **[Rule 1] The buttons.** The page allowed only the shipped button for each action. It lists all 47 names now.
4. **Two rounds of the last commits.** The false purpose was found after the first bindings, so pages and bindings have a second pair of commits.
5. `audio.cjs` needed no change.

**Size.** `RootScene.cs` has 328 lines (327 before), `FoundationRoot.cs` 276 (274), `RunFlow.cs` 451 as before. `RootScene` had 19 of 20 methods and 15 of 15 fields before, and only the body of `Restore` changed. The strict build holds the limits.

`actuals.tokens` counts the whole difference with the removed lines. Most of it is generated pages.

## Not proven

- No window test and no packaged build ran. The headless start proves that the packaged client files are found.
- **Allowed values of texts.** For a text field the page still names only the shipped value, also where the game takes another one, like the English name of a zombie. Only the ranges of numbers are measured.
- Some fields are checked and kept, but a run does not use them: `interactionRadius` of a portal, `phase` and `projectileOrigin` of the tower archers, the height of a tree. Their purposes say so.

## For later plans

- A new field needs an entry in `field-notes.json` first, then the pages, the total in four places of `text-data.cjs`, and the chain.
- Whoever removes a field from `buildings.json` must let its reader accept the old field first (U-50).
- `RootScene.Restore` still has one argument, for plan 16.
- The world data script builds by itself with a limit of 60 seconds. Build before it.

## Self-Check: PASSED

The eleven new files exist, and the 19 commits are in the branch.
