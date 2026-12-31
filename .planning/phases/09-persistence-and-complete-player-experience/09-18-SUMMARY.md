---
phase: 09-persistence-and-complete-player-experience
plan: "18"
subsystem: player-texts
status: complete
tags: [localization, catalog, fonts, configuration, hash-chain, living-fights, R24, R11, U-08, issue-51]
requires: ["09-16: settings and the open run of a profile", "09-17: notices", "09-25: true configuration fields and field-notes.json"]
provides: [player-text scan, HudNotices, HudNoticePart, HudCopy, StyleFonts, ControlCopy and RunMenuCopy as objects, HubResources.IsOpen, PlayerTextTests, ConfigurationTextTests, content-chain.cjs]
affects: ["plan 19 empties the inventory folder", "plans 19 and 22 use content-chain.cjs", "plans 21 and 22 run the changed window drivers", "plan 22 shows issue 51 in a picture", "plan 23 closes issue 51"]
tech-stack:
  added: []
  patterns: [a service gives a key and not a sentence, a color follows a marked part and not words, a test asks the real reader what a documented text means, one tool renews all stored check sums]
key-files:
  created:
    - src/godot-game/tools/player-text/scan.cjs
    - src/godot-game/tools/player-text/scan.test.cjs
    - src/godot-game/tools/player-text/allow.json
    - src/godot-game/tools/player-text/README.md
    - src/godot-game/tools/asset-pipeline/content-chain.cjs
    - src/godot-game/tools/asset-pipeline/content-chain.test.cjs
    - src/godot-game/game/foundation/hud/HudNotices.cs
    - src/godot-game/game/foundation/hud/HudNoticePart.cs
    - src/godot-game/game/foundation/style/StyleFonts.cs
    - src/godot-game/game/docs/controls-and-saves.md
    - src/godot-game/tests/verification/PlayerTextTests.cs
    - src/godot-game/tests/verification/ConfigurationTextTests.cs
    - .planning/phases/09-persistence-and-complete-player-experience/09-18-words.json
  modified:
    - src/godot-game/game/content/text/en.json
    - src/godot-game/game/content/text/expanded.json
    - src/godot-game/game/content/schema/fields-*.json
    - src/godot-game/tools/asset-pipeline/field-notes.json
    - src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs
    - src/godot-game/tools/asset-pipeline/cases/text-data.cjs
    - src/godot-game/game/foundation/inventory/FoundationInventoryArt.cs
    - src/godot-game/game/docs/README.md
    - docs/content/fields.md
decisions:
  - "U-94 to U-102: texts, keys and notices"
  - "U-103 to U-110: the merge of the living fights"
  - "U-111: the fonts of the computer are switched on in the game, not in the shared theme"
  - "U-112: the page of the fields lists the texts that the game takes at one field alone"
  - "U-113: the picture of an item follows from its ID"
  - "U-114: the hash chain is a tool of the repository"
requirements-completed: []
metrics:
  duration: about 5 h 50 min from the start of the plan to the last checks
  completed: 2026-12-31
actuals:
  tokens: 1249848
  tasks: 4
  commits: 23
plan_head_before: 5d02ddd3ec558500b50fbf4d29c3c40a8f9a4e1f
plan_head_after: eb9b3ca7ddbeb1eb9bebaea53112566e647fc4c5
---

# Phase 9 Plan 18: Player texts from the catalog Summary

**Every player text outside the inventory folder comes from the catalog, a scan in `basic.repository` keeps it so, and names in other scripts are drawn with the fonts of the computer.**

The plan had four tasks and two extra tasks. The merge of the living fights (pull request 64) stands between task 2 and task 3. `tokens` is a quarter of the characters in the own commits, without the merge. Most of it is generated tables.

`requirements-completed` is empty on purpose. UX-07 also needs the inventory, which plan 19 does.

## What works now

- **Texts (tasks 1 and 2).** Controls, menus, LAN list, profiles, HUD, notices and the spectator card read the catalog. No color or focus depends on words.
- **Fonts (task 3, issue 51).** `StyleFonts.Allow` switches on the fonts of the computer in the run screens. The inspection hub stays without them, so its checks see the packaged fonts only.
- **Page of the fields (extra task B).** `docs/content/fields.md` names the texts that the game really takes at each field.
- **Guide (task 4).** It names the files of a profile, the saves, the open run, the heavy blow, the shove and the page Picture.
- **Extra task A** was done with tasks 1 and 2.

## Commits

| Commit | What |
| --- | --- |
| `1d419d02` | Task 1: the scan |
| `83d76c37`, `ea39be49`, `60e171af`, `2df92b1e` | Task 2 in three steps and one repair of the scan |
| `91efa6e7` to `7073aa86` | The merge of dev with its repairs |
| `e4ee9aeb` | Task 3: the fonts |
| `08d67b22`, `40e22639` | Extra task B and the repair of two controls |
| `8c28a0d7`, `eb9b3ca7` | Task 4: the guide, then the bindings alone |

`a6d8634e`, `af64c13a` and `1576e444` are handover pages.

## Numbers of the scan

| Moment | Texts in allowed places |
| --- | --- |
| Before the plan | 300 |
| After task 1 | 299 |
| Task 2, first and second commit | 216, then 193 |
| Task 2, third commit | 149 |
| Now, after the merge | 150, all in `game/foundation/inventory/` |

The scan ends with `texts=0 allowed=150 keys=856`. `--words` ends with `words=620 open=0`. The plan expected about 450 single words; the code grew. Six of the words that were judged as texts still stand in the inventory folder.

The catalog has 1212 rows (927 before the plan). New families: `controls.*`, `menu.run.*`, `menu.sound.*`, `menu.controls.*`, `menu.keys.*`, `menu.profile.*`, `menu.join.cancelled`, `lan.*`, `hud.*`, `spectator.*`, `inventory.*`. dev brought 22 rows.

## Glyphs

Characters without a picture in the engine, headless, on this Windows PC. Normal and bold gave the same numbers, and so did both packaged fonts.

| Name | Switch off | Switch on |
| --- | --- | --- |
| 王小明的营地 | 6 of 6 | 0 |
| Анна | 0 of 4 | 0 |
| أحمد | 4 of 4 | 0 |
| さくら | 3 of 3 | 0 |
| Élodie | 0 of 6 | 0 |

The result depends on the fonts of the computer. Linux was not measured.

## The page of the fields

The shipped files hold 1084 text fields. 202 take any text, 69 have more than one choice (21 of them are buttons), and 813 take one text.

Before, 804 named only the shipped text and 259 named nothing.

- "Choices" means: these texts load while all other fields stay as shipped. Rows that belong together must change together, and the related fields stand beside the list (U-112).
- `ConfigurationTextTests` gives each field a nonsense word. When it loads, the page must say "any text". When it is refused, each listed choice must load.
- It also tries other known names, but only at the first and the last row of each place, and not where the reader says that exactly one text is right. A missing choice in a middle row could stay unseen.
- **A fault of the game came out and is repaired (U-113).** Another `canonicalIcon` in `items.json` loaded, and then the HUD, the inventory and the food page stopped with `INVENTORY_ICON_ID`. The item ID alone decides the picture now.

## The hash chain

`node src/godot-game/tools/asset-pipeline/content-chain.cjs` replaces the scratch scripts. The steps stand in `src/godot-game/tools/README.md`.

1. Run it after a change of a text, a configuration file, a guide or the specification, before the commit. After the commit, use `--base <commit before>`.
2. Commit.
3. `asset-bindings.cjs --write`, commit alone, then `--check` prints `valid=180`.

A second run changed no file. The SHA-256 of `packs/text-data.json` is `fbb0d6f1d30781110740403e9dda45d394b63f38cac0dc74a89de1a4b89d8124` (229924 bytes). The tool stops with `CHAIN_AMBIGUOUS` when two changed files had the same bytes before.

## The merge of dev

LAN protocol 11. The rules of phase 9 are section 17.16 of the specification, the living fights are 17.15. There are 19 actions with a button. A save holds the field `Fight` of a survivor. Older saves still load: `SavedDaysTests`, `OldLayoutTests` and `OldLayoutItemTests` pass. The decisions are U-103 to U-110.

## Changed tests, old and new check

**Tasks 1 and 2**

- `CampCopyTests`: 552 required keys, now 840. `PersistenceCopyTests`: 209 rows, now 497, each with its exact text in both catalogs.
- `RunMenuModelTests`, `ControlBindingsTests`, `MapControlTests`, `TargetChoiceTests`, `SurvivorsUiStateTests`, `CampSitePanelTests`: the same final texts, now through the catalog.
- `CampaignHudTests`: 62 rows, now 63. `campaign-window.test.cjs`: the action names come from `en.json` and not from the code. **Both were red since `83d76c37`** until they were repaired in this plan.
- `OutcomeCardTests.HostLeft_AfterADefeat_NamesTheDay`: one text for two reasons, now one exact text for each (U-98).
- `FoundationLanServicesTests`, `DiscoveryAdaptersTests`, `FoundationServiceSubstitutionProof`: "not empty" or a length, now exact texts.
- `FrozenConfigurationTests`, `SaveStoreTests`: a save opened by the name "Player 1", now by the ID (U-100).
- `persistence/compatibility.cjs`: line 2 of a row begins with "Host: ".

**The merge**

- Protocol 10, now 11. `ClientFileTests`: 17 bindings, now 19. `FightNumbersTests`: 61 numbers, now 64; the size check of 2 MiB went with the descriptions, and `ContentInspectorTests` checks 1 MiB; the check of `dismemberment` went with the unused field.
- `FightTileTests`, `FightViewTests`, `PictureSettingsTests`: the same texts through the catalog.
- `FightImpactTests`, `FightShoveTests`, `FightWindUpTests`: "nothing is saved", now what is saved and what is not (U-104).
- `CampaignCoherenceTests`, `CampaignTableExtremesTests`, `PortalDefenseTests`: they compare more, because `FightDriver.Calm` is gone.
- `ZombieTargetTests`, `CampaignTableExtremesTests`: a load keeps a blow in the air, so the times or the start of the scene changed. `SaveEnumTests`: one more last value.
- `SavedDaysRun`, `RunResumeTests` (scene `squad`): only the scene changed (U-109).
- `survivors-drivers.test.cjs`: a constant, now the rule and the file. `persistence/host.cjs`, `killed.cjs`, `battle.cjs`: the way through the menus and the fight; the checks are the same.
- `BuildFixture` copies the two client files. Four tests of `EnforcementTests` could not build their copy without them.

**Task 3, extra task B and task 4**

- `data.foundation`, `data.items-combat`: the control `ordinal-item-id` expected `ITEM_REFERENCE`. The list of choices refuses the ID first now, with `CHOICE`. A new control `unlisted-item-id` proves that. The old controls with a wrong text keep their reason: they get a list with that one text more, so they still reach the check behind it.
- `ConfigurationFieldTests`, `ConfigurationRange`: some helpers are internal now. No check changed.

## Checks

All on `eb9b3ca7` with a clean tree, unless the row says something else.

| Check | Result |
| --- | --- |
| Strict build | PASS 1/1 |
| `basic.repository`, `basic.headless` | PASS, 41 s and 34 s |
| `survivors.headless.*` (12), `persistence.headless.*` (11), `camp.headless.walls`, `campaign.headless.lan.outcomes` | PASS 25/25, 647 s |
| `text.catalog`, `text.compatibility`, `text.support-catalog`, `text.support-native`, `data.foundation` | PASS 5/5, 12.4 s, 68.3 s, 11.2 s, 44.1 s, 6.2 s; the call 208 s |
| `data.items-combat`, `economy`, `world`, `zombies`, `remaining` | PASS 5/5, 161 s |
| 65 test classes | 1516 of 1516, 136 s |
| Driver self-tests in `tests/scenarios` | 1183 of 1183 |
| Self-test of the scan | 12 of 12 |
| `asset-bindings.cjs --check` | `valid=180` |

Failed on the way and repaired:

- `data.foundation` and `data.items-combat` were red on `08d67b22`. `40e22639` repairs them, so that one commit does not pass alone.
- The guide grew over its limit of 16384 bytes, and eight tests of `DocumentationProjectTests` were red before the commit. The controls, texts and saves have a page of their own now. The limit is unchanged.

E-51 is `Phase09_E051_MissingKey_Fails`, E-52 is `Phase09_E052_OtherScripts_StayExact`, UI 43 is `UI43_OtherScripts_EqualAfterLoad`. The prohibition N-02 (no path of the host for a guest) is proven by the judge `paths` in the `persistence.headless` rows.

**Time of the new tests.** `ConfigurationTextTests` takes 4.7 s for 36 cases, the three tests of task 3 less than 1 s. The whole `basic.pure` did not run again. It took 326.8 s of its 360 s after the merge, so expect about 333 s.

## Size of the two root types

The limits are 500 lines, 20 methods, 15 fields and 95 coupled types. Methods count constructors but not `Dispose`. The coupled types come from a temporary copy with a low limit.

| Type | Lines | Methods | Fields | Coupled types | After 09-16 |
| --- | --- | --- | --- | --- | --- |
| `RootScene` | 343 | 17 | 15 | 79 | 81 |
| `RunFlow` | 448 | 18 | 10 | **92** | 91 |

The constructor of `RunFlow` is at the limit of 40 for a method. The page of 09-16 counts 19 methods in `RootScene`, because it counted `Dispose` too.

## Deviations from the plan

- The keys follow the code of today and not the table of the plan (U-96).
- `HudCopy` is a class more than planned. `RunMenuPanel` holds its texts in the property `Words`.
- [Rule 1 - Bug] The name of an icon stopped three screens (U-113), commit `08d67b22`.
- [Rule 3 - Blocking] The guide has a second page, commit `8c28a0d7`.
- The check of the plan for ASCII test names reports one name in this shell, `BuildingPresentationTests.Work_InvalidState_IsRejected` with `∞`. It is older than this plan and depends on the language of the shell. With `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` all 6497 names are ASCII.

## Not proven

- No row with a game window ran. Changed window drivers for plans 21 and 22: `run-menu.cjs`, `survivors-rendered.cjs`, `campaign-window.cjs`, `campaign-lan.cjs`, `survivors-lan.cjs`, `survivors-packaged.cjs`, `survivors-solo.cjs`.
- Nobody saw the page Picture, the fight pictures or names in other scripts on a real screen.
- No export ran, and nothing ran on Linux.

## For the next plans

- **19:** The rows of the inventory exist. Six judged words and 150 places are left. Literals like `attacks` or `damage` in `InventoryItemFacts` are codes that the scan reports because of the file name; move them or give them a place that the rules know. Give each new single word its judgement in `09-18-words.json`.
- **19 and 22:** Use `content-chain.cjs`. A changed number of catalog rows touches `CampCopyTests`, `PersistenceCopyTests`, `PlayerCopyTable` and `CampaignHudTests`.
- **21 and 22:** With the long texts a new profile gets a long first name. A new entry in Settings or in the main menu breaks each driver that counts keys.
- **All:** The guide has 1264 bytes left. `git add` a new page before `DocumentationTests`. A new text field needs its choices in `field-notes.json`. `RunFlow` has room for 3 coupled types.
- **23:** Issue 51 can be closed after the picture of plan 22.

## Self-Check: PASSED

The 13 created files exist, the 15 named commits are in the branch, and the counts of the tests stand in the code. The checks above come from the reports of their runs.
