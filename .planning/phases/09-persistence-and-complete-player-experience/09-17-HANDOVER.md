# 09-17 Handover: tasks 1 to 3 are done, task 4 is open

**Plan:** 09-17, target selector on E. **Start commit:** `091fc176`. **Next step:** task 4 of `09-17-PLAN.md`, then `09-17-SUMMARY.md`.

## Commits

| Task | Commit | Subject |
| --- | --- | --- |
| 1 | `6cff87ee` | feat(09-17): E asks when two targets are in reach |
| 2 | `e45d9fb6` | feat(09-17): order, focus and lost rows of the target list |
| 3 | `5fb713a5` | feat(09-17): hint and prompt follow the same rule as E |

The summary measures its `commits:` value from the file `gsd-plan-head-before-09-17` in the git folder of this worktree. It holds the start commit.

## What works now

- `TargetChoice.Find` is the one rule. E, the world hint and the rally prompt all ask it. With one target everything is as before. With two or more, E opens the list, the hint shows the number and the prompt has no key.
- The order is main building, rally, building places from left to right, people and items. A tie goes by ID.
- The list leaves the world to the player. Walking goes on. Opening and closing end held buttons once, so a drawn bow is let down and its release shoots nothing. No button starts an attack while the list is open.
- The row for people and items opens the inventory without the stash, in its list and in its number.
- U-90 in `09-DECISIONS.md` says what each button of the mouse does.

## Files beyond the list of the plan

- `TargetLayout.cs`, `TargetText.cs`, `TargetKeys.cs` and `TargetKey.cs` in `game/foundation/campaign/` keep `TargetChoice` and `TargetPanel` inside the size limits.
- `TargetKeysTests.cs`, `TargetWorld.cs` and `TargetRecording.cs` in `tests/verification/` hold the tests of the keys and the helpers.
- `CampaignViewFrame` has `Targets` and `Several`, so the panel and the prompt of one frame use one answer.
- `InventoryPaneExternal` keeps both limits of its window in one field, because it had 15 fields already.
- `TargetSelector` is registered in `FoundationDrawObserver.cs` and in `textLayers` of `survivors-rendered.cjs`. `campaign.Targets` is registered in `publicMembers` of `campaign-records.cjs`.

## Changed old tests

| Test | Old check | New check |
| --- | --- | --- |
| `Phase08_E145_RallyAndSiteAtTheSameDistance_…` | One winner or none, six places, both orders | The exact list of targets, same places and orders. The name now ends in `BothInFixedOrder` |
| `Phase08_E146_NothingInReach_…` | No winner | No rally in reach and the exact list, same inputs. The name now ends in `GivesNoRally` |
| `Signal_RallyWins_SilencesTheSite` | The hint is silent, E does nothing for the site | Both are counted, also with the site nearer, and the hint shows 2. Now `Signal_RallyAndSite_AreBothCounted` |
| `CampaignObservation_Record_HasEveryPart` | Eight parts | Nine parts, with the fields of `Targets` and of its rows |

The number of cases in each old class is as at the start: RallyPrompt 44, CampSitePanel 24, CampWindowChrome 7, CampaignHud 35, CampInteraction 9. `FoundationCampWindow` has 499 lines, 16 methods and 15 fields. `RallyPanel` has 336 lines, 17 methods and 14 fields.

## Checks so far

| Check | Result |
| --- | --- |
| `basic.strict-build` after each task | passed |
| `basic.headless` after task 1 | passed; its records show the open list with four rows |
| Seven classes of task 3 (six of the plan and TargetKeysTests) | 197 passed, none failed or skipped |
| CampaignSurface, OutcomeCard, MapView, MenuKey, HandButtons, FoundationRunner and both SurvivorsInventory classes after task 3 | 113 passed, none failed or skipped |
| `edge-check.cjs 08` | exit 0 |
| Faults put in on purpose | task 2: 34 cases failed; task 3: 3 cases failed. All faults were taken out again |

Most of the rules of task 2 came with task 1, because the first slice needed them. So most tests of task 2 were green at once. The faults put in on purpose are the proof that they can fail.

## Red rows, and why

One run after task 3, report `.local/runs/game-tests/c41bd7c1-b148-4fa8-93cb-f3cb577ffa5d`:

| Row | Result | Where it stopped |
| --- | --- | --- |
| `campaign.headless.lan.outcomes` | passed, 41.6 s | The new part of the record passes the check for private data |
| `survivors.headless.lan-privacy` | **failed**, 29.3 s | E at the main building waits for the camp window. The list is open with the main building and people and items (84) |
| `camp.headless.walls` | **failed**, 35.0 s | E waits for the camp window. The list is open with the main building, the barracks and people and items (5) |
| `campaign.headless.assault` | **failed**, 41.1 s | E at `left.rally` waits for the squad. The list is open with the rally, Tower 1 (left) and people and items (8) |

The frames of all three failed rows show the open list at the place of the stop. The drivers still press E once and wait. Task 4 changes that. Other rows that press E beside two targets are red for the same reason until then.

- At the rally the list has a third row, people and items. The check of the plan for "the rally and the tower" must allow it.
- With an open list the first Escape only closes the list. The way out of a run (`run-menu.cjs`) then waits for the menu. This made the second message in two of the failed rows. It goes away when the drivers choose a row.

`basic.repository` is also red, for one self-test. `OffersOf_EachState_HasTheWordsOfTheView` in `campaign-window.test.cjs` reads `RallyText.cs` and looks for `usable ? …`. The word is now `keyed`: usable and no other target. The test and `campaign-window.cjs` change together in task 4 (step 4 below), so the judge knows both lines. The four files of driver self-tests have 1027 tests: 1026 passed and this one failed.

Times before any change, on `091fc176`: `campaign.headless.assault` 95.3 s and `camp.headless.walls` 32.0 s, both passed.

## Open work: task 4

1. Write `tools/gameplay-checks/target-choice.cjs`: a pure function that gives `{path, down}` or null and throws for a missing or disabled row. Its tests go into `camp-drivers.test.cjs`.
2. Change every press of `key.interact` in these places, unless one target is certain there:
   - `camp-headless.cjs` 374, 1348, 1463, 1717
   - `camp-solo.cjs` 207, 481, 623, 1087, 1790, 2357
   - `campaign-headless-lan.cjs` 555, `campaign-headless.cjs` 3427, `campaign-lan.cjs` 296
   - `campaign-solo.cjs` 89, 563, 572
   - `survivors-headless.cjs` 861, 996, `survivors-rendered.cjs` 576, `survivors-solo.cjs` 273
3. These presses stay: `camp-headless-lan.cjs` 412 (a dead guest), `campaign-headless.cjs` 4264 and `campaign-solo.cjs` 949 (keys under the defeat), and `tools/game-tests/headless.cjs`. No driver under `tests/scenarios/persistence` presses E.
4. `campaign-window.cjs`: a prompt without the key is right with two targets and wrong with one. Its self-test needs both ways.
5. Add the steps of the plan for `Camp` and `Nearby` to `lanPrivacy`, for two sites to `camp.headless.walls`, and for the rally with a tower to `campaign.headless.assault`.
6. Apply the rule of 1.4 for the time limits. The limits are 60 s for `camp.headless.walls` and 150 s for `campaign.headless.assault`.
7. If a driver names a node path in a new file, look at `FoundationRunnerTests.Evidence_InvalidRecords_CannotPass` first. It checks that such paths are declared.

A row's path in the list and the way without a window: Down as often as needed, then Enter. The rows take no engine focus, so `activate` does not work on them.

## Checks that are still owed

- Self-tests of the drivers: camp, campaign, campaign-window and survivors.
- `campaign.headless.assault`, `camp.headless.walls`, `survivors.headless.lan-privacy`, `basic.headless`, `basic.strict-build`, `basic.repository`, `campaign.headless.lan.outcomes`.
- Every active `campaign.headless.*`, `camp.headless.*` and `survivors.headless.*` row whose driver changed.
- Unit classes: all of the above and HandSaveTests, FoundationRunnerTests, SavedDaysTests, OldLayoutTests, OldLayoutItemTests.
- No window driver has run. Plans 21 to 23 run them first. Nobody has looked at the list on a screen yet.
