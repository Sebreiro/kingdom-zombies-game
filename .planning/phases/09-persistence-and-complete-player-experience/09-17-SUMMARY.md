---
phase: 09-persistence-and-complete-player-experience
plan: "17"
subsystem: target-selector
status: complete
tags: [target-selector, interact-key, world-hint, rally-prompt, scenario-drivers, U-90, U-91, U-92, U-93]
requires: ["09-16: verifyNearby in headless.cjs is ready for campaign.Targets", "09-26: the texts of target.*"]
provides: [TargetChoice, TargetPanel, TargetSelector, campaign.Targets, "target-choice.cjs (targetRow)", "useTarget, aimTarget and closeTargets in the drivers without a window", "useTarget, openTargets and reachHint in the drivers with a window"]
affects: ["plan 18 lists TargetSelector in its draw layers", "plan 20 judges the layer of TargetSelector", "plan 21 drives the list in a window for the first time", "plan 23 looks at the list"]
tech-stack:
  added: []
  patterns: [one function answers which targets E has for the key and the hint and the prompt, a driver names the target it wants by kind and ID]
key-files:
  created:
    - src/godot-game/game/foundation/campaign/TargetChoice.cs
    - src/godot-game/game/foundation/campaign/TargetKey.cs
    - src/godot-game/game/foundation/campaign/TargetKeys.cs
    - src/godot-game/game/foundation/campaign/TargetKind.cs
    - src/godot-game/game/foundation/campaign/TargetLayout.cs
    - src/godot-game/game/foundation/campaign/TargetReport.cs
    - src/godot-game/game/foundation/campaign/TargetRow.cs
    - src/godot-game/game/foundation/campaign/TargetText.cs
    - src/godot-game/game/foundation/campaign/surfaces/TargetPanel.cs
    - src/godot-game/tests/verification/TargetChoiceTests.cs
    - src/godot-game/tests/verification/TargetKeysTests.cs
    - src/godot-game/tests/verification/TargetRecording.cs
    - src/godot-game/tests/verification/TargetWorld.cs
    - src/godot-game/tools/gameplay-checks/target-choice.cjs
  modified:
    - .planning/phases/09-persistence-and-complete-player-experience/09-DECISIONS.md
    - docs/workflow/shared-game-tests.md
    - src/godot-game/game/foundation/IInputWorkspace.cs
    - src/godot-game/game/foundation/RootCampaign.cs
    - src/godot-game/game/foundation/automation/FoundationDrawObserver.cs
    - src/godot-game/game/foundation/camp/CampWindowSignal.cs
    - src/godot-game/game/foundation/camp/CampWindowSiteState.cs
    - src/godot-game/game/foundation/camp/FoundationCampInteraction.cs
    - src/godot-game/game/foundation/camp/tabs/CampSiteFlow.cs
    - src/godot-game/game/foundation/camp/tabs/FoundationCampWindow.cs
    - src/godot-game/game/foundation/campaign/CampaignObservation.cs
    - src/godot-game/game/foundation/campaign/CampaignViewFrame.cs
    - src/godot-game/game/foundation/campaign/CampaignWorkspace.cs
    - src/godot-game/game/foundation/campaign/RallyPrompt.cs
    - src/godot-game/game/foundation/campaign/RallyReach.cs
    - src/godot-game/game/foundation/campaign/RallyText.cs
    - src/godot-game/game/foundation/campaign/surfaces/OutcomeCard.cs
    - src/godot-game/game/foundation/campaign/surfaces/RallyPanel.cs
    - src/godot-game/game/foundation/inventory/FoundationBagWorkspace.cs
    - src/godot-game/game/foundation/inventory/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/inventory/InventoryInputRules.cs
    - src/godot-game/game/foundation/inventory/InventoryPaneExternal.cs
    - src/godot-game/tests/scenarios/camp-drivers.test.cjs
    - src/godot-game/tests/scenarios/camp-headless.cjs
    - src/godot-game/tests/scenarios/camp-lan.cjs
    - src/godot-game/tests/scenarios/camp-solo.cjs
    - src/godot-game/tests/scenarios/campaign-drivers.test.cjs
    - src/godot-game/tests/scenarios/campaign-headless-lan.cjs
    - src/godot-game/tests/scenarios/campaign-headless.cjs
    - src/godot-game/tests/scenarios/campaign-lan.cjs
    - src/godot-game/tests/scenarios/campaign-records.cjs
    - src/godot-game/tests/scenarios/campaign-solo.cjs
    - src/godot-game/tests/scenarios/campaign-window.cjs
    - src/godot-game/tests/scenarios/campaign-window.test.cjs
    - src/godot-game/tests/scenarios/survivors-drivers.test.cjs
    - src/godot-game/tests/scenarios/survivors-headless.cjs
    - src/godot-game/tests/scenarios/survivors-rendered.cjs
    - src/godot-game/tests/scenarios/survivors-solo.cjs
    - src/godot-game/tests/verification/CampaignHudTests.cs
    - src/godot-game/tests/verification/RallyPromptTests.cs
    - src/godot-game/tools/game-tests/headless.cjs
requirements: [UX-02]
requirements-completed: []
estimate:
  tokens: 150000
actuals:
  tokens: 58668
  tasks: 4
  commits: 7
plan_head_before: 091fc17680588750775d069ab2fef9f2c2bdd279
plan_head_after: 9480b3879dfc84542720319c68b605181f1d2f70
metrics:
  duration: about 126 min
  completed: 2026-12-30
---

# Phase 9 Plan 17: Target selector on E Summary

With two or more things in reach, E opens a list and does nothing else until the player chooses a row. The hint in the world and the prompt at a rally follow the same rule.

## What works now

- **One target:** E uses it at once, and hint and prompt are as before.
- **Two or more:** E opens a list beside the survivor. The order is main building, rally, building places from left to right, people and items. The hint gives the number, for example "3 things in reach (E).", and the prompt at the rally has no key.
- **Choosing:** Up, Down and Enter, a second E, or a click. Escape closes only the list. A row that cannot be used is dim and gives the reason.
- **The world goes on.** Walking works while the list is open. Opening and closing it ends held buttons, so a drawn bow is let down without a shot. No button starts an attack.
- **People and items** can be opened at the main building too. There the shared stash is neither in the list nor in the number.
- No save, no protocol number and no `compatibility` value changed (D-06). The list is only a part of the client.

## Commits

| Task | Commit | Message |
| --- | --- | --- |
| 1 | `6cff87ee` | feat(09-17): E asks when two targets are in reach |
| 2 | `e45d9fb6` | feat(09-17): order, focus and lost rows of the target list |
| 3 | `5fb713a5` | feat(09-17): hint and prompt follow the same rule as E |
| 4 | `30ae164d` | test(09-17): drivers choose their target by name |
| 4 | `9480b387` | test(09-17): the number of targets is no news in a silent game |

Two more commits, `0618f533` and `f1b8ce0e`, hold only the handover between two executors. The commit of this summary deletes that file. Pull request 62 was merged before the start of the plan (`a8c7027f`), so nothing had to be merged in between.

## Checks

`9480b387` is the last commit with code. It changes one line in `campaign-records.cjs` and adds a self-test. The rows of the second table ran on `30ae164d`, just before it. None of them uses that line, so they did not run again.

On `9480b387`:

| Check | Result | Time in s |
| --- | --- | --- |
| `basic.strict-build` | pass | not measured |
| `basic.repository` | pass | 33.8 |
| `basic.headless` | pass | 32.1 |
| 19 unit test classes, with every touched one | 352 passed, 0 failed, 0 skipped | 24.3 |
| Self-tests of the drivers: camp, campaign, campaign-window, survivors | 1040 passed, 0 failed, 0 skipped | not measured |
| `edge-check.cjs 08` | exit 0 | not measured |
| `survivors.headless.lan-privacy` | pass | 22.3 |
| `camp.headless.walls` | pass | 33.1 |
| `campaign.headless`: assault, retaliation, defenders, victory, exploration | 5 of 5 pass | 94.6, 35.2, 31.7, 21.6, 19.7 |
| `campaign.headless.lan`: waves, outcomes, exploration | 3 of 3 pass | 39.2, 31.3, 55.7 |
| `persistence.headless`: battle, list, saves, exit, settings, killed | 6 of 6 pass | 67.8, 33.4, 31.9, 40.3, 34.6, 38.0 |
| `persistence.headless.lan`: compatibility, host, return, join, loss | 5 of 5 pass | 8.5, 13.1, 22.8, 13.9, 45.7 |

On `30ae164d`:

| Check | Result | Time in s |
| --- | --- | --- |
| The other 6 rows of `survivors.headless` | 6 of 6 pass | 1.4 to 3.8 |
| The other 22 rows of `camp.headless`, with the 3 LAN rows | 22 of 22 pass | 3.4 to 141.7 |
| `campaign.headless`: nights, sources, archetypes, belongings, retreat, barriers, returns, defeat | 8 of 8 pass | 121.9, 78.9, 199.7, 104.2, 255.3, 62.8, 31.9, 52.2 |
| `campaign.headless.lan`: start, orders | 2 of 2 pass | 94.4, 27.0 |

One row failed on `30ae164d`: `campaign.headless.retaliation`. Its judge names every new value of the record and found the number of the targets, which fell to 1 when a person left the main building. U-93 and the second commit of task 4 are the answer.

**Times of the two rows with a limit in the plan.** The rule: a limit rises only when 1.4 times the slowest pass no longer fits.

| Row | Before the plan | After | Limit |
| --- | --- | --- | --- |
| `campaign.headless.assault` | 95.3 | 98.8, 94.9 and 94.6 | 150, unchanged |
| `camp.headless.walls` | 32.0 | 32.6, 29.0 and 33.1 | 60, unchanged |

No limit was changed, so `08-SCENARIOS.md` stays as it is. One other row has little room: `camp.headless.main-tiers` passed in 44.1 s with a limit of 60 s, and 1.4 times that is 61.8 s. Its time before this plan was not measured here.

**The tests can fail.** Faults put in on purpose made 34 cases of task 2 and 3 cases of task 3 fail, and were taken out again. The three tests of `targetRow` failed first against an empty function, and the test of U-93 failed before its line changed. Before task 4, `lan-privacy`, `walls` and `assault` were red with the open list in their frames, because their drivers pressed E once and waited.

## What the scenario rows prove with the list

- **`campaign.headless.assault`:** the first E at the rally opens the list and changes neither the money nor the last order. The rows are the rally, Tower 1 and people and items (8). Escape closes the list. The squad is sent from its row, and the tower opens from its row.
- **`camp.headless.walls`:** both building places stand in the list from left to right, and each row opens its own place.
- **`survivors.headless.lan-privacy`:** at the main building the row for people and items opens the inventory without the stash. The number leaves the stash out.
- **`campaign.headless.lan.orders`:** two players open the list at the same rally and press the last key together (U-92).

## Sizes

| Type | Lines | Methods | Fields | Lines before |
| --- | --- | --- | --- | --- |
| `FoundationCampWindow` | 499 | 16 | 15 | 500 |
| `RallyPanel` | 336 | 17 | 14 | 333 |
| `TargetPanel` | 352 | not counted | not counted | new |
| `TargetChoice` | 272 | not counted | not counted | new |

The limits are 500 lines, 20 methods and 15 fields. The strict build checks them.

## Changed older tests and drivers

| Test or driver | Old check | New check |
| --- | --- | --- |
| `Phase08_E145_RallyAndSiteAtTheSameDistance_…` | one winner or none, six places, both orders | the exact list, same places and orders; the name ends in `BothInFixedOrder` |
| `Phase08_E146_NothingInReach_…` | no winner | no rally in reach and the exact list, same inputs; the name ends in `GivesNoRally` |
| `Signal_RallyWins_SilencesTheSite` | the hint is silent and E does nothing for the site | both are counted, also with the site nearer, and the hint shows 2; now `Signal_RallyAndSite_AreBothCounted` |
| `CampaignObservation_Record_HasEveryPart` | eight parts | nine parts, with the fields of `Targets` and of its rows |
| `basic.headless`, the two hints of `verifyTransitions` | "Shared stash out of reach." at the start, "Main building in reach (E)." at the camp | "3 things in reach (E)." and "4 things in reach (E).", still word for word (U-91) |
| `openSite` in `camp-headless.cjs`, `walls` | E opens the nearest place, the other one comes from the list of the panel | the list of E has both places in order, and each row opens its own; the list of the panel is still checked |
| `pressRally` and `firstSquad` in `campaign-headless.cjs` | one E sends the squad | the row of the rally sends it, after a check that E alone sends nothing |
| `raceToSend` in `campaign-headless-lan.cjs` | both press E together | both choose the rally first and press the last key together |
| `everChanging` in `campaign-records.cjs` | the list of near people and the main building in reach are no news | the number of targets is none either; a new self-test holds that an open list, a row and a rally in reach are news (U-93) |
| `OffersOf_EachState_HasTheWordsOfTheView` | reads `usable ? …` in `RallyText.cs` | reads `keyed ? …` and that `keyed` means usable and no other target |
| `promptState` and `takesKey` in `campaign-window.cjs` | the prompt of a usable offer has the key | with one target it must have the key, with two it must not; the self-test has both ways |
| `GuestSiteHint_NearestSiteInReach_Named`, `guestSiteHint` in `camp-lan.cjs` | with two places in reach the hint names the nearest | with one place it names that place; with two it gives the number, and the list must hold every place in reach |
| the hints of `camp-solo.cjs` and `camp-lan.cjs` at the main building | the main building is named | the same with one target, the number with more |
| the two places in `camp-solo.cjs` | E opens the nearest place | both rows open their own place |

The number of cases in each of the older unit classes is as before. No test was removed or skipped.

**Changed drivers that only had self-tests,** because they need a window: `survivors-rendered.cjs`, `survivors-solo.cjs`, `camp-solo.cjs`, `camp-lan.cjs`, `campaign-window.cjs`, `campaign-solo.cjs` and `campaign-lan.cjs`. The self-tests do not run every changed step of them.

**Presses of E that stay without a choice,** because no list can open there: a dead player (`camp-headless-lan.cjs`, `camp-solo.cjs`), the defeat screen (`campaign-headless.cjs`, `campaign-solo.cjs`), the open map or inventory (`campaign-solo.cjs`) and the open camp window (`camp-solo.cjs`). `verifyMap` and `verifyNearby` in `headless.cjs` have their own step for the list from plan 16.

## Deviations from the plan

1. **`headless.cjs` changed** in two expected texts (U-91). The plan says that this file does not change. `basic.headless` was red after task 3 because of them, and the handover did not know it.
2. **More files than planned.** `TargetLayout`, `TargetText`, `TargetKeys` and `TargetKey` keep the two main types inside the size limits. `TargetKeysTests`, `TargetWorld` and `TargetRecording` hold tests and helpers. `CampaignViewFrame` has `Targets` and `Several`, so one frame uses one answer.
3. **A third row at the rally.** The plan expects the rally and the tower. People and items are in reach there too, so the check allows that row and no other.
4. **`shared-game-tests.md`** now says how a driver uses E.
5. Most rules of task 2 came with task 1, because the first slice needed them. The faults put in on purpose are the proof for their tests.

`catalog.json`, `camp-headless-lan.cjs`, `FoundationRoot`, `RootScene` and `FoundationWorldInput` did not change.

## Decisions

- **U-90:** what each button of the mouse does while the list is open.
- **U-91:** the smoke expects the number of the targets in the hint.
- **U-92:** two players at one rally go to the row first and press the last key together.
- **U-93:** the number of the targets is no news in a silent game, everything beside it is.

No issue draft was written. No package was installed. Nothing in the code is a stub, and there is no new network surface.

## What a later plan must know

- **Drivers:** `useTarget(state, peer, kind, id)` presses E and chooses the row. The kinds are `Camp` (`main`), `Rally`, `Site` and `Nearby` (`nearby`). It works with one target too. A bare press of E is right only where no list can open.
- **Records:** `campaign.Targets` has `Open`, `Focus`, `Count` and `Rows` with `Kind`, `Id`, `Text` and `Enabled`. `Rows` is empty while the list is closed, but `Count` is always there.
- **Escape:** with an open list the first Escape closes only the list. `menu` in `survivors-rendered.cjs` knows this step.
- **People walk past.** The number changes when a worker or a guard comes near, so a driver must take the hint and the number from the same draw. `reachHint` does this.
- **Plan 18:** `TargetSelector` stands in `FoundationDrawObserver`. **Plan 20:** it also stands in `textLayers` of `survivors-rendered.cjs`.
- **Plan 21:** run the seven drivers above first. A click goes to `TargetSelector/Rows/<index>/Text`, because only the text of a row is in the draws. `TargetChoiceTests` has the seven rows and both ends of the world.
- **Plan 23:** look at the list with seven rows, beside the rally prompt, over the victory card and at both ends of the world.

## Not proven yet

- No driver with a window ran, and nobody has looked at the list on a screen. Its place, its colors and its size are only checked by numbers.
- `requirements-completed` is empty. UX-02 also stands in plans 21 and 23, and its proof in a window is still open.

## Self-Check: PASSED

All 14 created files are there, the 5 commits of the tasks are in the branch, and every row of the tables ran with this result.
