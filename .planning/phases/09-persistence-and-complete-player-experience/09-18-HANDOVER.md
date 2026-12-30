# Handover of plan 09-18

Written at the first planned handover point: task 1 is done, and the first of the three commits of task 2. The plan starts at `5d02ddd3` (`gsd-plan-head-before-09-18` in the git folder holds it). `origin/dev` had nothing new at the start.

## Done

| Commit | What |
| --- | --- |
| `1d419d02` | Task 1: the scan with its self-test, README, impact tag, `basic.repository`. `menu.sound.save-failed` comes from the catalog |
| `83d76c37` | Task 2, first commit: all 270 rows, `ControlCopy` and `RunMenuCopy` as objects, `09-18-words.json` |

Checks on `83d76c37`: strict build PASS 1/1. Unit tests 271 passed, 0 failed, 0 skipped: CampCopyTests, PersistenceCopyTests, ControlBindingsTests, ControlSettingsTests, ControlsPageModelTests, MapControlTests, RunMenuModelTests, SaveNoticesTests, SaveServiceTests, TargetChoiceTests, SoundSettingsTests, FoundationLanLifecycleTests, CampSitePanelTests, DocumentationTests, FoundationRunnerTests. Scan self-test 12 of 12. Scan `texts=0 allowed=216 keys=838` (after the small correction of the scan in the next commit). `--words` ends with `words=587 open=0`. No row of `check.cjs` other than `basic.strict-build` ran yet.

## Numbers for the summary

- Scan with an empty list before the plan: `texts=300`. After task 1: `allowed=299`. Now 216. At the end only the inventory folder is left.
- Single words: 587 different ones, 576 in `names`, 14 entries in `texts` with 13 different words. The review found these that no rule sees: You, kg, Following, Durability, session, sessions, Profile, Player, Nearby, Carried, Survivor (`InventoryPaneScreen`), Broken. "Shared" and "Survivor" in `InventoryTargetLabels` are found by a rule too and stand in the list because the plan asks for it. The plan expected about 450 words; the code grew.
- The catalog has 1192 rows (927 before, 270 new, 5 `source.` rows replaced). `NewRows` 479, `RequiredIds` 822.
- RootScene now has 333 lines and still 19 methods. The coupled types did not get more, because `ControlNames` takes the catalog and makes the `ControlCopy` itself. RunFlow is unchanged.

## What is different from the plan

- `RunMenuCopy` is an object with `(FoundationCampCopy copy, ControlCopy controls)`. `SaveLine`, `HostNote`, `Failure`, `ReasonId` and `Percent` stay static, because the notices and the save screen use them without a menu. `RunMenuPanel` has 15 fields, so it holds the object in the property `Words`.
- `ControlNames` takes the catalog and offers `Copy` (the `ControlCopy`).
- The new keys stand in `game/foundation/camp/PlayerCopyIds.cs` (`PlayerCopyIds.All`), which `FoundationCampCopy.RequiredIds` includes. So a catalog without one is refused at the start. The rows of the inventory are in this list too. No check hides a row that no code uses: `PersistenceCopyTests` compares every row whose source is `09-UI-SPEC.md` with `PersistenceCopyTable` and the new `PlayerCopyTable`, in both catalogs, used or not. Nothing fails for a row without a use, and the scan does not report one.
- Keys follow the code of today, not the tables of the plan: `controls.listen.not-left`, `controls.listen.not-left-right`, `menu.keys.exit-failed`, `menu.run.stay`, `menu.profile.row`, `menu.profile.playing-as`, `lan.available`, `lan.join`, `lan.host`, `hud.load.value`. The table names `controls.unset.left`, `controls.unset.both`, `lan.address.example`, `lan.cancel`, `lan.lost`, `lan.timed-out`, `lan.closed` and `spectator.transferred`; no such text stands in the code today, so there is no row.
- More rows for 09-19 than its list has, because the code has these texts now: `inventory.survivor`, `inventory.equipment.title`, `inventory.ground.drop`, `inventory.slot.name.cloak`, `inventory.bag.{nearby,carried}` as whole lines with name and depth, `inventory.fact.{stamina.strike,stamina.shot,food.health,food.stamina,holds,holds.none}`, `inventory.value.items`. `attacks`, `damage`, `strike`, `shot` and similar literals of `InventoryItemFacts` are names of fields and codes; the scan reports them only because of the file name, so 09-19 must move them to another file or give them a place that the rules know. "Opening stash page…" has one row, `inventory.send.browse`.
- These rules of the scan are more than the plan says: arguments of a thrown call (`throw fields.Refuse(...)`), of `_log`, `TryGetProperty` and `ValueEquals` are no texts; a literal for an argument `field:` is no key; the folders `sound/` and `camp/audio/` name sounds with keys of their own. A single word with a full stop is a sentence only with a capital first letter.

## Changed tests so far (old check, new check)

- `CampCopyTests`: 552 required keys, now 822.
- `PersistenceCopyTests`: 209 rows, now 479, each with its exact text in both catalogs. Four counted rows more.
- `RunMenuModelTests`, `ControlBindingsTests`, `MapControlTests`, `TargetChoiceTests`: the same final texts, now through the shipped catalog. The constants `Idle` and `SaveFailed` are gone, and the tests hold the words themselves.
- `ControlCopy_CatalogTexts_NameTheButtonsInUse` runs over `expanded.json` too, with the same number of marked texts.

## Next: second commit of task 2 (start menu, LAN, profiles, session)

All rows exist. Places, from `allow.json`: `core/session/SessionOpening.cs`, `Foundation.tscn` (11 texts), `FoundationCopy.cs`, `menu/FoundationBrowser.cs`, `menu/LocalProfileService.cs`, `menu/MenuProfilePane.cs`, `network/LanDiscoveryService.cs`. Remove each entry when its file is empty; an entry without a match fails the scan.

- `FailureReason` of both services becomes a key. Users: `FoundationDiagnostics` lines 113 and 115 (keep the same content in the record), `FoundationNativeRegression` line 224, `FoundationServices` lines 39 to 81, `MenuProfilePane` lines 33 and 63, `FoundationRegressionDiscovery`, `DiscoveryAdaptersTests` line 30 (it checks the length 76 of the text), and the two replacements in the tests.
- `FoundationCopy`: `menu.join.cancelled`, and `Host` with `lan.host` (extra task A1, U-57).
- B-16 (extra task A2): the row `campaign.defeat.session-over` exists. `campaign/OutcomeState.cs` line 77 shows `campaign.defeat.host-left` for both reasons (U-55). Use the new row for a lost host and keep the old one for a host that ended the session. `OutcomeCardTests` and `CampaignHudTests` line 1102 pin the text.
- Remove `Roster/Waiting` (scene line about 456, `FoundationDrawObserver` about line 76, the check in the plan names the search).
- Search `tests/scenarios` and `tools` for each changed text. "2/4 players" and the empty LAN list are the only changed words.

## Then: third commit (HUD, spectator card, world), then the second handover point

- The words `lefthand` and so on: `HudPaneActions.AddTile` makes the node name from the label today. `HudNotices` as the table of the plan; the status codes stand in `FoundationHudState` lines 245 to 262.
- `hud.you` is "P{number} (You) · {name}" and `hud.player` "P{number} · {name}", as the roster shows them today. The plan wrote " · You".
- `FoundationCoordinator` is full (15 fields, 455 lines) and `WorldHint` stands there with five sentences. It has no catalog; the caller has one.
- At the end set `allow.json` to its one entry and run `--words`. It fails for a judged text that still stands in its file.

## Open after that

Task 3 (fonts), extra task B (texts in `docs/content/fields.md`), task 4 (guide, chain, content rows), decisions from U-94 on. No decision is written yet. The three decisions of the plan and these belong into `09-DECISIONS.md`: the keys follow the code of today; all new keys are required at the start; the words of the lost host.

The check sums of the content are stale now (`packs/text-data.json` changed). Only task 4 repairs that.

## Owed runs

Nothing beyond the classes above ran. At the end: the checks of the plan's `<verification>`, `basic.headless`, `basic.repository`, all active `persistence.headless.*` rows, `campaign.headless.lan.outcomes`, `camp.headless.walls`, active `survivors.headless.*` rows whose text or driver changed, the five content rows, `asset-bindings.cjs --check`. Classes: PlayerTextTests, SurvivorsUiStateTests, SurvivorsRecoveryTests, CampaignHudTests, OutcomeCardTests, CampaignSurfaceTests, FoundationLanServicesTests, DiscoveryAdaptersTests, HubResourceRetentionTests, ThemeLayoutTests, DocumentationProjectTests, ConfigurationFieldTests, HandSaveTests, SavedDaysTests, OldLayoutTests, OldLayoutItemTests, and the classes above again.

## Traps

- Python is not installed. Edit scripts in Node work well.
- `DocumentationTests` reads the index of Git: a new file must be added with `git add` before the test, or its link counts as broken.
- The build limits a method to 60 lines and wants constants before constructors.
- `node src/godot-game/tools/player-text/scan.cjs` with a changed `allow.json` prints the exact places in a second.
- No driver and no window script was changed until now, because no visible text changed.
