# Handover of plan 09-18

Written at the second planned handover point, and brought up to date after the merge of `origin/dev` (`eedd6bc7`, living fights): tasks 1 and 2 are done, with extra task A. The plan starts at `5d02ddd3` (`gsd-plan-head-before-09-18` in the git folder holds it). Next is task 3.

## Done

| Commit | What |
| --- | --- |
| `1d419d02` | Task 1: the scan with its self-test, README, impact tag, `basic.repository`. `menu.sound.save-failed` comes from the catalog |
| `83d76c37` | Task 2, first commit: all new rows, `ControlCopy` and `RunMenuCopy` as objects, `09-18-words.json` |
| `ea39be49` | A small repair of the scan |
| `60e171af` | Task 2, second commit: start menu, LAN list, profiles, session, with `lan.host` (U-57) and B-16 |
| `2df92b1e` | Task 2, third commit: HUD, spectator card, world. `allow.json` has its one entry |

Checks on the code of `2df92b1e`:

- Strict build PASS 1/1. Scan `texts=0 allowed=149 keys=836`, self-test 12 of 12, `--words` ends with `words=585 open=0`.
- 354 unit tests ran after the third commit. One was red, `Phase09_E051_MissingKey_Fails`, because its own expectation was wrong: the check at the start already refuses a missing item name. It is corrected, and `PlayerTextTests` with `CampaignSurfaceTests` then passed (29 of 29). Classes: PlayerTextTests, SurvivorsUiStateTests, SurvivorsRecoveryTests, CampSitePanelTests, CampaignHudTests, OutcomeCardTests, CampaignSurfaceTests, CampClockTests, LateJoinTests, SessionReturnTests, SurvivorsPublicationTests, PersistenceCopyTests, CampCopyTests, ControlBindingsTests, MapControlTests, RunMenuModelTests, ExplorationTests, DocumentationTests.
- After the second commit: FoundationLanServicesTests, DiscoveryAdaptersTests, ProfileSettingsTests, FoundationLanLifecycleTests, FrozenConfigurationTests, SavedDaysTests, OldLayoutTests, OldLayoutItemTests, HandSaveTests, SaveConversionTests, SaveStoreTests, SetupVisitTests, CampVictoryTests, CampDefeatTests, FoundationRunnerTests. Five tests were red in the first run and are repaired (see "Changed tests").
- Driver self-tests in `tests/scenarios`: 1132 of 1133. The one red test is repaired, and its file then passed (183 of 183).
- Rows: `basic.headless`, `persistence.headless.settings`, `persistence.headless.lan.compatibility` PASS 3/3.
- **`asset-pipeline.text.compatibility` PASS, measured early.** The two check sums were set in the working tree only and taken back. The whole row took 65 s, its longest part (the native controller) 25 s of the 60 s limit. So the larger catalog is no problem of time. Without fresh sums the row stops at once with `TEXT_COMPAT_BINDING content/packs/text-data.json`.

## The merge of dev (living fights, pull request 64)

It stands between task 2 and task 3 (decision U-17). Its decisions are U-103 to U-110.

| Commit | What |
| --- | --- |
| `91efa6e7` | The merge with all joined code, texts, saves and tests |
| `1cf7c74a` | Repairs after the first unit runs, code words, decisions |
| `6013a090` | Sum of the text pack in `packs/compatibility.json`, then the bindings alone (`54020e5c`) |
| `ba6bd280` | Self-test of the death hold reads the zoom from the presentation file |
| `ab599324` | Tests that load a zombie in the middle of its blow |
| `a7166f52`, `a383d13b`, `7073aa86` | Drivers: the page Picture in the menus, the way out of a fight scene, the saved battle, the button of the map |

What is new for the next tasks:

- LAN protocol **11** (both sides had 10). The search still asks `KZ?` without a number.
- Specification: 17.15 is the living fights of dev, the rules of phase 09 are **17.16**.
- 19 actions with a button: Heavy blow (Ctrl) and Shove (F) are new. An old key file that uses Ctrl or F leaves the new action without a button (U-108).
- The page "Picture" stands in Settings of the start menu and in the menu of a run. Its file is `picture.json` in the folder of the profile.
- A save holds the field `Fight` of a survivor (stagger, fall, blow of a zombie in the air, last shove). Readers: `core/snapshot/SnapshotFightData.cs` and `SnapshotFightRecords.cs`.
- A guest works out lost blood from the rule files of its host. The numbers of `blood` are read by `FightNumbersReader` with the rules of a client file.
- The hit pause is used only by the drawing (`FightStage`, `FoundationAppearance`). A save, the way out and the target list do not know it.

Tests that the merge changed, old check and new check:

- Protocol tests: 10, now 11. `ClientFileTests`: 17 bindings, now 19. `FightNumbersTests`: 61 numbers, now 64 (colour of the acid); messages name file and field like every client file; the check of the size of 2 MiB went, because the file has no descriptions any more, and `ContentInspectorTests` checks 1 MiB and one byte more; the check of `dismemberment` went with the field, which nothing reads.
- `FightTileTests`, `FightViewTests`: the same final texts, now through `HudNotices` and the catalog. The feedback has the status and not a text.
- `PictureSettingsTests`: texts through the catalog, exact refusals. New: two profiles, a damaged file, the old shared file.
- `FightImpactTests`, `FightShoveTests`, `FightWindUpTests`: dev said "nothing of a fight is saved", now each test compares what is saved and what is not (U-104).
- `CampaignCoherenceTests` (E155), `CampaignTableExtremesTests`, `PortalDefenseTests`: `FightDriver.Calm` before the comparison is gone, so they compare more than on dev.
- `ZombieTargetTests`: `Place` saves and loads, and a load keeps the blow in the air now. So the zombie turns back after its wind-up, and the edited save is taken after the blow landed (times 450 ms later); new: a blow in the air without a target is refused. `CampaignTableExtremesTests` begins the loaded fight without a blow in the air, because it loads it with other tables. `SaveEnumTests`: `ItemActionStatus` has `Rejected` as its last value.
- `SavedDaysRun`, `RunResumeTests` (scene `squad`): only the scene changed, see U-109.
- `survivors-drivers.test.cjs`, death hold: compared with a constant, now with the rule of `WorldCamera.ZoomOf` and the file.
- `BuildFixture` copies the two client files. Without them four tests of `EnforcementTests` cannot build their copy. The project file names both since `ff3fd27a` (09-25), so by the code they were **red since then**; nobody ran them on that commit now. `Check_TrackedProjectText_AcceptsCurrentCheckout` had the same cause before the merge: three trailing spaces in `structures.json`, which stand in `af64c13a` too.
- `persistence/host.cjs`, `persistence/killed.cjs`: the menus have "Picture" now. `persistence/battle.cjs`: the warriors win unhurt in the joined fights, so the player goes to a zombie, is struck and leads it home. The checks of both battles are the same.
- `run-menu.cjs`: the three fight scenes of dev are left through the page of the failed save (U-110). `network.cjs` and `survivors-rendered.cjs` ask for it.
- New: `FightSaveTests`, `ControlFile_OldFileUsesCtrlAndF_NewActionsWaitWithoutAButton`, `Guest_OtherCombatFile_GivesTheBloodOfTheHost`, two actions in `TargetKeysTests`.

Window drivers that changed: `run-menu.cjs` (page Picture, two actions, way out of a fight scene), `survivors-rendered.cjs` (the same way out), `campaign-window.cjs` (names of the two actions), `campaign-lan.cjs` (walks back after a push), `survivors-lan.cjs`, `survivors-packaged.cjs`, `survivors-solo.cjs` (from dev). None of them ran in this merge. `menu-navigation.cjs` is unchanged, because "Picture" stands behind Settings.

Checks after the merge (each with its real result):

- `basic.pure` PASS, **326.8 s of the 360 s limit** (299.5 s before the merge). There are 33 s left, so a plan with many new unit tests must look at this number. The first run had five red tests in three classes, repaired in `ab599324`.
- `basic.repository` PASS (36 s), `basic.headless` PASS.
- `persistence.headless.*` 11 of 11: 8 in the first run (527 s), `lan.host`, `battle` (148 s) and `killed` (117 s) after the repairs of `a7166f52`.
- `survivors.headless.*` 12 of 12 (139 s). `camp.headless.*` 23 of 23 (771 s).
- `campaign.headless.*` 18 of 18: 15 in the first run (1376 s), `defeat`, `victory` and `exploration` (195 s) after the menu walk was repaired.
- `lan-checks.network.discovery-profile` and `.lifecycle` PASS (141 s).
- Content rows `asset-pipeline.text.*` 4 of 4 and `asset-pipeline.data.*` 6 of 6. `data.remaining` was red once (the button of the map had moved in the list).
- `asset-bindings.cjs --check` PASS with `valid=180`. Scan `texts=0 allowed=150 keys=856`, `words=619 open=0`. Driver self-tests green.
- `verification.rules`, `verification.engine`: PASS. Before the repair of `BuildFixture` four tests of `rules` were red.
- Not run: every row with a game window or an export. They belong to plans 21 and 22.

## Numbers for the summary

- Scan with an empty list before the plan: `texts=300`. Allowed places after task 1: 299 texts, after the first commit of task 2: 216, after the second: 193, now 149, all in the inventory folder.
- Single words: 619 different ones after the merge (585 before), 14 entries in `texts` with 13 different words. The review found these that no rule sees: You, kg, Following, Durability, session, sessions, Profile, Player, Nearby, Carried, Survivor (`InventoryPaneScreen`), Broken. "Shared" and "Survivor" in `InventoryTargetLabels` are found by a rule too and stand in the list because the plan asks for it. The first eight have moved. The other six stand in the inventory folder for 09-19. The plan expected about 450 words; the code grew.
- The catalog has 1212 rows after the merge (1190 before it: 927, 268 new, 5 `source.` rows replaced; dev brought 22). `NewRows` 497, `RequiredIds` 840. The field tables have 3514 rows (3371 before). Two rows of the first commit went again, because nothing used them (U-102).
- RootScene 336 lines, still 19 methods; it knows no new type. RunFlow is unchanged. FoundationCoordinator 433 lines (455 before), because the hint about the place moved to `HudCopy.World`. FoundationDiagnostics is at 20 of 20 methods. HudRunScene still has 20 of 20 methods.
- Coupled types of RootScene were not measured again.

## What is different from the plan

- `RunMenuCopy` is an object with `(FoundationCampCopy copy, ControlCopy controls)`. `SaveLine`, `HostNote`, `Failure`, `ReasonId` and `Percent` stay static, because the notices and the save screen use them without a menu. `RunMenuPanel` has 15 fields, so it holds the object in the property `Words`.
- `ControlNames` takes the catalog and offers `Copy` (the `ControlCopy`).
- The new keys stand in `game/foundation/camp/PlayerCopyIds.cs` (U-97). The rows of the inventory are in this list too. No check hides a row that no code uses, and nothing fails for one.
- Keys follow the code of today (U-96): `controls.listen.not-left`, `controls.listen.not-left-right`, `menu.keys.exit-failed`, `menu.run.stay`, `menu.profile.row`, `lan.available`, `lan.join`, `lan.host`, `hud.load.value`. The table names `controls.unset.left`, `controls.unset.both`, `lan.address.example`, `lan.cancel`, `lan.lost`, `lan.timed-out`, `lan.closed`, `menu.profile.number` and `spectator.transferred`; no such text stands in the code today, so there is no row. `hud.you` is "P{number} (You) · {name}" and `hud.player` "P{number} · {name}", as the roster shows them.
- New class `HudCopy` beside `HudNotices`: the words of the load, the rest, the values and the hint about the place.
- The frame record: `FoundationDiagnostics.Faults` holds the two texts of the services, set by `RootScene.Report`, so `profileError` and `discoveryError` keep their content. The row `persistence.headless.settings` compares `profileError` word for word. No refused action stands in the record, so nothing had to be formatted there.
- `RefusedHands` asks for the marked part and not for the kind of the action.
- More rows for 09-19 than its list has, because the code has these texts now: `inventory.survivor`, `inventory.equipment.title`, `inventory.ground.drop`, `inventory.slot.name.cloak`, `inventory.bag.{nearby,carried}` as whole lines with name and depth, `inventory.fact.{stamina.strike,stamina.shot,food.health,food.stamina,holds,holds.none}`, `inventory.value.items`. `attacks`, `damage`, `strike`, `shot` and similar literals of `InventoryItemFacts` are names of fields and codes; the scan reports them only because of the file name, so 09-19 must move them to another file or give them a place that the rules know. "Opening stash page…" has one row, `inventory.send.browse`.
- These rules of the scan are more than the plan says: arguments of a thrown call (`throw fields.Refuse(...)`), of `_log`, `TryGetProperty` and `ValueEquals` are no texts; a literal for an argument `field:` is no key; the folders `sound/` and `camp/audio/` name sounds with keys of their own. A single word with a full stop is a sentence only with a capital first letter.
- With the test catalog of the long texts (`expanded.json`) a new profile now gets a long first name. The window rows with long texts must expect that (plans 21 and 22).

## Changed tests so far (old check, new check)

- `CampCopyTests`: 552 required keys, now 820.
- `PersistenceCopyTests`: 209 rows, now 477, each with its exact text in both catalogs. Four counted rows more.
- `RunMenuModelTests`, `ControlBindingsTests`, `MapControlTests`, `TargetChoiceTests`: the same final texts, now through the shipped catalog. The constants `Idle` and `SaveFailed` are gone, and the tests hold the words themselves.
- `ControlCopy_CatalogTexts_NameTheButtonsInUse` runs over `expanded.json` too, with the same number of marked texts.
- `CampaignHudTests`: 62 campaign rows, now 63, because of `campaign.defeat.session-over` with its exact text. **Both tests were red since `83d76c37`** and nobody had run them.
- `campaign-window.test.cjs`, `ControlsShown_MissingCutOrEmptyRow_IsAViolation`: it searched the 17 action names in `ControlCopy.cs`. Now it compares them with the rows in `en.json`. **Red since `83d76c37` too.**
- `OutcomeCardTests.HostLeft_AfterADefeat_NamesTheDay`: one text for both reasons, now one exact text for each (B-16, U-98).
- `FoundationLanServicesTests`: a row says "Host: Equal · 192.168.1.2" (was "Equal · 192.168.1.2"), and a host without a name gives only the address. The searching text, "2 sessions" and the three texts of the profile faults are exact now; before, some were only "not empty".
- `DiscoveryAdaptersTests`: the length 76, now the exact text.
- `FoundationServiceSubstitutionProof`: "not empty", now two exact texts.
- `FrozenConfigurationTests`, `SaveStoreTests`: they opened a save under the name "Player 1", which was the literal of the first record. Now they use the ID of the player (U-100). The comparison of the whole state is the same.
- `SurvivorsUiStateTests`, `CampSitePanelTests`: the same exact texts through `HudNotices`, `HudCopy` and the catalog.
- `persistence/compatibility.cjs` and its self-test: line 2 of a row begins with "Host: name · address". This is a headless row and passed.
- New: `PlayerTextTests` (E-51, E-52, a name with braces T-09-86, the table of the notices, the hint, the faults).

No window driver was changed. The spectator card, the roster and the HUD keep their words. The roster says "1/4 players" for one player now; no driver compares that.

## Decisions

U-94 to U-102 are written. The merge wrote U-103 to U-110. Next free: **U-111**. The font decision of the plan ("The font switch is set in the game and not in the shared theme or in `project.godot`") belongs to task 3 and is not written yet.

## Open

1. **Task 3** (fonts). Nothing is begun. `FoundationInventoryArt` loads `InspectionTheme.tres` in its constructor and gives only `packaged.DefaultFont` to `StyleTheme.Build`. The call of `StyleFonts.Allow` belongs between these two lines. `HubResources` has `_sessions` and no `IsOpen` yet. `new LocalProfileService(directory: ..., copy: CampClockTests.Copy())` is the constructor for `UI43_OtherScripts_EqualAfterLoad`. `PlayerTextTests.Word` has three of the scripts already.
2. **Extra task B** (text fields in `docs/content/fields.md`). Nothing is begun. The pages come from `tools/asset-pipeline/field-notes.json` and the `data-*.cjs` scripts, see "The hash chain" in 09-25-SUMMARY.md.
3. **Task 4** (the bindings are fresh after the merge; do this again after every change of a text, a content file or a guide): fetch `origin/dev`, guide, chain, bindings, content rows. For the texts alone the chain is short: `text-data.cjs --author` writes `packs/text-data.json` too. Then its SHA-256 stands once in `packs/compatibility.json` and once in `packs/delivery.json`. After the merge the value is `3561b693d54c…` with 228180 bytes. Commit. `asset-bindings.cjs --write`, commit its two files alone, `--check`. When extra task B changes the field tables, use the whole chain with `scratchpad/m64/chain.sh`. It does the same as `scratchpad/chain/run.sh` with the parents of the merge, and it takes about three minutes instead of much longer.
4. The owed runs, the summary, and the end of this page.

## Owed runs

All of it once on the last code commit: the checks of the plan's `<verification>`, `basic.headless`, `basic.repository`, all active `persistence.headless.*` rows, `campaign.headless.lan.outcomes`, `camp.headless.walls`, active `survivors.headless.*` rows whose text or driver changed, the five content rows, `asset-bindings.cjs --check`. All driver self-tests in `tests/scenarios`. Classes: HubResourceRetentionTests, ThemeLayoutTests, DocumentationProjectTests, ConfigurationFieldTests, ControlSettingsTests, ControlsPageModelTests, SoundSettingsTests, TargetChoiceTests, SaveNoticesTests, SaveServiceTests, and all classes named above again.

## Traps

- A new entry in the menus "Settings" or "Main" breaks every driver that counts keys: `campaign-headless.cjs` (`setKeys`), `persistence/killed.cjs`, `persistence/host.cjs`. A new action moves the later ones in `bindings`.
- A test helper that edits a saved run and loads it (`Place` in `ZombieTargetTests`) keeps a blow in the air now. Let it land first.
- A test that steps in seconds can carry two bodies past each other. Take steps of one second or less for a fight.
- A driver that holds the time of the world must not use `campaign.walk`: its last part waits for real time and never ends.
- `sh` does not know `KZ_GODOT`. Without it two tests of `runner.test.cjs` and `EngineNoticeTests` fail with `GODOT_MISSING`.
- Python is not installed. Edit scripts in Node work well.
- `DocumentationTests` reads the index of Git: a new file must be added with `git add` before the test, or its link counts as broken.
- The build limits a line to 120 characters and a method to 60 lines, wants constants before constructors, and checks the indent of wrapped arguments and of `?:` lines (SCR0009). It stops at the game project first, so faults of the test project show only in the next build.
- `--words` also counts new node names. Give each new single word its judgement in `09-18-words.json`.
- A changed count in the catalog touches `CampCopyTests`, `PersistenceCopyTests`, `PlayerCopyTable` and `CampaignHudTests` for the rows of the campaign.
