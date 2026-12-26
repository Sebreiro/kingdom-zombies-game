# Review round 4: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `bc97a9460f6c949c4893984480d372479eae9492`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 4, lane L01: results of round 3, package 11, generated content

**LANE CLEAN.** 8 results accepted, 0 refused. No finding.

#### 1. Lane, commit, what was read

- Commit `bc97a9460f6c949c4893984480d372479eae9492`. HEAD is `cb7ac1e1`; the only difference is `08-REVIEW.md`.
- **Read completely:** the diff `b1869a83..6b80b784` of the product code, the tools, the drivers, the tests and `08-SCENARIOS.md`; the files `MapIdReader`, `PortalPlaceReader`, `MapPlace`, `MapWindow`, `MapBody`, `UpkeepDuty`, `GuardErrand`, `PortalRetaliation`, `CampaignTableExtremesTests`, `asset-bindings.cjs`.
- **Read in part:** `CampaignTableLimitsTests`, `MapIdTests`, `GuardErrandTests`, `CampaignCoherenceTests`, `ZombieTargetTests` (changed or named parts), `CampWorldReader`, `CampStructuresReader`, `RunCampPolicy`, `RoleDuty`, `GuardGeometry`, `PortalReader`, `SpitReader`, `campaign-solo.cjs` (the night), `campaign-headless.cjs` (limits), `suites.cjs`, `scenario-group.cjs`, `windows-input.ps1`, `runner.test.cjs`, `text-data.cjs`, `data-foundation.cjs`, `data-camp.cjs`, `data-campaign.cjs`.
- **Not read by eye:** the 2.7 MB of `docs/content/fields.md` and the generated JSON files. A script compared them with their generators (section 4). I did not read the text rows one by one.

#### 2. Results of round 3

"Broken copy" is a copy of the core in my scratch folder with one rule taken out, run against the built tests. The unbroken copy passes.

| Finding | Result | Proof |
| --- | --- | --- |
| R3-L01-01 | accepted | Broken copy: the last statement of `Equipment` gives null for a guard at its post. Both rows of `Errand_GuardThatMayNotLeave_PutsOnCarriedGearAtThePost` ("attack", "mate away") fail |
| R3-L02-01 | accepted | `MapIdReader.Read` refuses control characters for all six groups. Broken copy without the check: 6 of 6 rows of `IdThatARunCannotHold_IsRefused` fail. The test has a line break, a tab, U+007F and U+0085 inside a word |
| R3-L03-01 | accepted, by reading | `campaign-solo.cjs:314` walks behind the wall before `drawsSince` (315). The additional draws of the walk change nothing, because `busiestSpan` ends at `CrowdUntil` and the two judges take only this span. The row itself did not run here |
| R3-L03-02 | accepted, by reading and unit test | `MapPlace.Leave` keeps the first waiting place, `MapBody.Show` takes it with its second look, `Hide` forgets it. Order of the calls followed for: one size, two sizes in a row, a long drag, close and open again. `Place_TwoSizesInTwoPictures_IsKept` and `Place_ClosedMap_IsForgotten` pass. Not seen in the engine |
| R3-L04-01 | accepted | The three inspection drivers export the two names, and these are exactly what only their `close` writes. `suites.cjs` compares the base name, so `inspection/terminal.json` fits. `EndFiles_EachDriverOfAGame_DeclaresTheLastRecords` now takes these drivers in and passes |
| R3-L04-02 | accepted | 46.7 s x 1.4 gives 70 s, 224.8 s x 1.4 gives 320 s. The sum of the page is 2,150 s, and the self-test compares it with the code. No page still has the old sum |
| R3-L04-03 | accepted | The page is right. Broken copy without the limit of six: `Slot_ManyTargetsTogether_KeepsEachLimit` and 5 other tests of `ZombieTargetTests` fail. The judge of `archetypes` asks only for two attackers |
| R3-L04-04 | accepted | `RunCampaign.cs:65` keeps the SHA-256 of the text, and the page now says so. The word "seed" is gone from the page |

#### 3. Package 11 as new code

No finding.

- **Two waves with one ID** (`PortalPlaceReader.CheckNames`). Only the retaliation ID joins two free names. The regular ID (`wave.regular.<day>.<source>`) and the defense ID (`wave.defense.<source>.<number>`) stay unique, also with dots in the names. Doubled portal IDs are refused earlier (`CampWorldReader.cs:98-106`). Broken copy: `PortalNamesThatMakeOneWaveId_AreRefused` fails.
- **Two archers with one ID** (`MapIdReader.CheckArchers`). It compares all towers with all socket names and the main building. The same socket name in several tiers counts once, so no right table is refused. Broken copy: `TowerNamesThatMakeOneArcherId_AreRefused` fails.
- **Half a character in an ID.** `CampaignFields.Text` gives null, so the word check refuses it. The comment is right.
- **Comment in `UpkeepDuty.Equipment`.** Right: `RoleDuty.Decide` runs first (`RunCampPolicy.Duties`), returns `Waiting`, and `Hook` ends the turn. The rule behind it is U-102, issue #50.
- **Comment in `CampaignCoherenceTests.Prepare`.** Right: `_provoked` is 0, 0, 20,000, 40,000.
- **Comment on `Drop-Held`.** Right: `reversal` holds `releaseKey`, and `Drop-Held` only handles `pointer` and `key`. The end of the driver frees the rest.
- **Limits of the combat table.** Each new limit equals the loader (`SpitReader`, `CombatDefinitionsReader`). `CampaignTableLimitsTests` tries each limit and a value beyond it, and the extremes test plays both ends.

#### 4. Generated content after the merge

All proved with scripts that wrote nothing into the tree.

| Question | Result |
| --- | --- |
| `asset-bindings.cjs --check` | PASS, 180 bindings |
| `docs/content/fields.md` equals its generator | equal |
| Documentation inside `text-data.json`: text, SHA-256, length, compressed bytes | equal |
| Rows of `en.json` equal the generator; `expanded.json` follows from them | equal, 583 texts |
| Bindings of `text-data.json` and `compatibility.json`: list and each hash | none stale |
| 31 file references in `delivery.json`, with the text pack and the guide pages | none stale |
| `pack-index.json` equals `normalizeCurrent` | equal, 135 files |
| `fields-economy`, `fields-world`, `fields-zombies` made again from tables and specification | equal |
| `sourceSha256` in `fields-foundation` and `fields-items-combat` | equals the merged specification, `83006fe2...` |
| 22 pinned sections of the specification | all right; the new section 17.10 changes none of them |
| Content cases `foundation`, `itemsCombat`, `zombies` called directly | PASS, 307, 788 and 657 fields |
| Old hashes of `dev` or of our side anywhere in the commit | none for the specification of our side, the guide page, the text pack and the field reference |
| Did the merge change a table, a text, a UI or a sound file? | No |

So 3dc269d3 and 0d65cccf hold only what follows from the sources. The large numbers in the diff (for example `portals-assaults.json` from 99,384 to 2,904 bytes) come from the merge, which had taken the index of `dev`.

#### 5. Questions and suggestions

1. `CheckNames` also refuses names such as `a` and `a.a.a`. Both waves would have the ID `wave.retaliation.a.a.a.a`, but they can never both exist, because a source must be alive. The refusal is careful and its message is true. Only the comment "so that the second one would never come" is not exact for this case. No repair needed.
2. The two calls of `MapPlace` in `MapWindow` (`Leave` before `Clear`, `Forget` in `Hide`) have no test; only `MapPlace` itself has one. A look at the scrolled map while the window changes its size in 08-42 would close this.

#### 6. Checks

| Check | Result |
| --- | --- |
| Built tests: `MapIdTests`, `GuardErrandTests`, `MapViewTests`, `CampaignTableLimitsTests`, `CampaignTableExtremesTests`, `CampaignCoherenceTests`, `ZombieTargetTests` | 336 of 336 pass |
| Broken copies of the core: 5 rules, one at a time | 5 of 5 seen by the tests |
| `campaign-drivers.test.cjs` | 137 of 137 pass |
| `runner.test.cjs` | 27 of 29 pass. The two `PreparedProject_...` tests need the Godot engine: the first stops with `GODOT_MISSING`, because `KZ_GODOT` is not set in my shell. The second misses the imported files. I did not run them with an engine, so they are open here |
| Tree after the work | clean; builds and outputs in my scratch folder are deleted |

**Not looked at:** the game and any window, the merge itself (L02), the map key (L03), the rows of the headless and window groups in a real run.

## Round 4, lane L02: the merge with pull request #49

#### 1. What was read

- Reviewed commit `bc97a946`. Merge `16168868`, first parent `10fdcb73` (ours), second parent `cf1eecf0` (`dev`).
- The real merge base is `3efe6510`. Against it 33 files changed on both sides, not 37. The other four in the list (`CampArtLayout`, `CampArtModel`, `FoundationCampWorld`, `PlantArtTests`) are byte for byte our side in the result, and `dev` did not change them after the base.
- For the 31 files of the list that are not JSON I counted each line in the base, in both parents and in the result, and looked at every line whose number is not "base plus both changes". I then read the diffs of the C# files, the two scenario files, `headless.cjs`, the README and the scene.
- Read completely: `FoundationRoot`, `FoundationInventoryWorkspace`, `InventoryPanePointer`, `FoundationInput`, `RootScene`, `RootCampaign`, `RootPlaces`, `PressRecord`, `CarriedPlacement`, `InventoryPaneSend`, `InventoryPaneBags`, `InventoryPaneMenu`, `InventoryInputRules`, `InventoryPanePress`, `InventoryModelItemPress`, `InventoryPaneHold`, `InventoryPaneScroll`, `FoundationBagWorkspace`, `FoundationRunMenu`, `RunMenuModel`, `ControlsPageModel`, `RunMenuPanel`, `RunMenuControlsPane`, `FoundationWorldInput`, `FoundationNearbyInput`, `FoundationAttackInput`, `CampaignWorkspace`, `OutcomeChoice`, `OutcomeState`, `OutcomePointer`, `OutcomeCard`, `DefeatScreen`, `MapWindow`, `RallyPanel`, `MapStrip`, `SurfaceContext`, `ControlBindings`, `ControlInput`, `ControlButton`, `ControlNames`, `ControlCopy`.
- Not read completely: `FoundationDiagnostics`, `FoundationHud`, `HudRunScene`, `HudPaneActions`, `FoundationCampWindow`, `FoundationSpectatorPanel`, `RunStash`, `FoundationDrawObserver`, the test files (their changes and the parts around them). The six generated JSON files belong to L01.

Paths below are relative to `src/godot-game/`.

#### 2. Findings

One finding.

##### R4-L02-01 (P3): A menu key that belongs to Interact, Inventory or Map is dead on the defeat screen and on the open map

- **Place:** `game/foundation/world/FoundationWorldInput.cs:206-210` and `:331-338`, with `game/foundation/campaign/CampaignWorkspace.cs:20-33`.
- **Condition:** The player gives Enter, Space, Tab or an arrow key to Interact, Inventory or Map. The page allows all of them (`ControlButton.Assignable`, `ControlBindings.Allowed`). Then the run is lost.
- **What happens, step by step:**
  1. After the 500 ms `DefeatScreen.Route` lets exactly these keys through, so that its own buttons get them (`DefeatScreen.cs:78`).
  2. No other reader takes the key, so `FoundationRoot._Input` gives it to `HandleKey`.
  3. `InWorld` finds Interact, Inventory or Map. `CommandOf` gives a command, and `HandleWorkspace` asks the workspace.
  4. `CampaignWorkspace.Handle` answers true for every command while `Defeated`.
  5. The root marks the event as handled. The button with the focus never sees the key.
- **Consequence:** That key does nothing on the defeat screen. With Inventory on Tab the focus does not move with Tab. With Interact on Space, Space does not press "New run". With two of these actions on Enter and Space, only the keypad Enter and the mouse still press a button. The same happens on the open map: with Interact or Inventory on Enter or Space the focused button "Close map" does not react, because an open map also uses up every command. The mouse, Escape and the map key still work there, so nobody is locked in. That is why it is P3.
- **Why it is new:** On our side E, I and M were fixed, so they never met a menu key. On `dev` there was no defeat screen and no map. The in-run menu is safe, because it takes its keys before (`FoundationRunMenu.Route`). An action of the world alone, such as Jump on Space, is safe too: `HandleKey` returns false without gameplay.
- **Rule:** Specification 17.10, "Fixed inputs": the keys inside menus cannot be changed. `08-UI-SPEC.md` line 539 (Tab, the arrows, Enter and Space work on the defeat screen) and line 375 (Enter and Space press "Close map").
- **State:** Confirmed by the code path. Steps 3 and 4 are also what tests fix: `CampaignHudTests` has the rows `defeat` with `Map`, `Interact` and `Inventory`, each used up, and they passed. Not seen in a running game. No test gives one of these actions a menu key.
- **Repair for the defeat screen:** let no key of a lost run reach the world input. `DefeatScreen.Route` already takes every key that is not its own, so in `RootScene.HandleKey`:

  ```csharp
  return !_campaign.Workspace.Defeated && _worldInput.HandleKey(key: key);
  ```

- **Repair for the map:** pass a command on to the focused button when its key is Enter, keypad Enter or Space and the command is not `Map`.
- **Test:** a step in the headless defeat row that gives Interact the Space key first and then presses "New run" with Space.

#### 3. The merge, file by file

No rule, guard, test or comment of one side is lost, doubled or turned around in the 31 files. The lines that differ from "both changes" are these:

| File | Difference | Judgement |
| --- | --- | --- |
| `initial-spec.md`, `game/docs/README.md`, `.csproj`, `FoundationDrawObserver`, `FoundationCampWindow`, `HudPaneActions`, `HudRunScene`, `InventoryPaneBags`, `InventoryPaneMenu`, `InventoryPaneSend`, both scenario files, `SurvivorsInventoryInteractionTests`, `SurvivorsStashTests` | None: exactly both changes | Good |
| `RunStash.cs` | Two methods moved to `CarriedPlacement` | Same text, same order of calls: storage first, then a free slot. `FitsNewCarried` and `HasRoom` of our side stay. Only the player's quick transfer calls the way with the slot (`ItemTransferPreparation.cs:126`), so a worker of the camp never gets an item into a slot by it |
| `FoundationRoot.cs` | `ProfileDirectory` and `Port` moved; one line joins both sides | `Mouse(pressed && !Covers, button)` has both rules: all mouse buttons, and none on the card |
| `RootScene.cs` | `ViewFrame` moved to `RootCampaign.Before`; `OpenLeave` is `OpenAlone(Leave)` | Same fields. The leave question still needs a ready session, the other two pages still need none |
| `FoundationDiagnostics.cs` | The two records moved to `PressRecord` | Same fields and names. They are also in the short records |
| `FoundationInventoryWorkspace.cs`, `InventoryPanePointer.cs` | The routing moved to `Route` | All our rules are there: hold, outside, clearing of the marks, the wait for a held press. The two uses of `mouse.Position` of `dev` got our covered point |
| `FoundationRunMenu.cs`, `RunMenuModel.cs` | One entrance for three pages | `Return` has all four cases, and `_alone` holds for Leave and Controls |
| `FoundationWorldInput.cs` | At `16168868` M is a fixed key, later an action | "The map opens without a survivor" is kept for keys and for mouse buttons |
| `Foundation.tscn`, `FoundationHud.cs`, `headless.cjs` | The hint is the longer text of `dev`; "M: Map." came back with `1b76ff88` | At `bc97a946` nothing is missing. "arrows" is "Left / Right arrows" again; 17.10 builds this text from the buttons |
| `RunMenuModelTests.cs` | One more summary line | Counting effect, no loss |

`OutcomeCardTests` was changed by the merge although only our side has it: `MouseHeld` became `AttackHeld`. With the shipped buttons it is the same question, so the test did not become weaker.

The statement of section 13.2 of the merge notes, that no behaviour changed with the moves, is right for all six rows.

#### 4. The meeting of the two changes

**Left click and Ctrl + click beside the victory card.** Clean.

- A press on the card never reaches a slot: the card stops the mouse and stays behind every panel in the child order, which decides the mouse in Godot (`SurfaceContext.KeepInFront`).
- A click is judged at the release. When the card comes up between press and release, `Route` turns the point into (-4096, -4096), so `Clicked` is false and the press is forgotten. Nothing opens and nothing is eaten.
- When the mouse moves onto the card with the button down, a drag begins without a target. Its release gives "Outside", and the item stays.
- Ctrl + click acts at the press and stores no press, so its release does nothing more.

**Nothing is eaten twice.** `Click` needs no waiting request, the present token and an item with the present stamp. A second press during the request takes the branch `Pending` and stores nothing. Our wait for a held press (`PaneHold`) can keep an old button on the screen, but then the stamp is old and the click does nothing.

**Defeat.** The panels lose their connection in the same frame. `Release` removes the layer, and `CancelPreview` forgets the drag, the press and the moved window. A later release finds nothing.

**Rally prompt.** It lets the mouse through. A mouse button given to Interact goes the same way as the key: `Act`, `Command`, `CampaignWorkspace.Handle`, `RallyPanel.Press`. A blocked offer still opens no other window.

**Open map.** It cannot open over a panel, so it never meets a drag. While it is open the world surface ignores the mouse and `TakeAction` gets `world: false`. A drawn bow is let down when a mouse button opens the map (`Refresh`, then `Move`, then `Cancel`).

**Controls page in the start menu while a new run waits.** Not reachable. `ReturnToMenu` closes the menu before the wait begins. During the wait `_Input` uses up every key and every mouse button before `_scene.Route`, so no click and no key can open the page or be captured. When the wait ends without a run, the menu works as usual.

**After a defeat.** An open controls page closes in the frame that shows the defeat, and `Close` ends the waiting of a field, so the first click on the defeat screen is not taken. A button that was captured just before has its release used up. After "Main menu" the page opens normally, also while the old session still closes.

**Controls page beside the victory card.** The menu lies over the card in the child order and in the drawing (57 over 56). While a field waits, a click where the card is becomes the button of the field and does not press "Continue". That is right, because the menu covers the card.

**Mouse buttons as world actions.** On the card no button is recorded as pressed, and its release is always recorded, so no direction can hang. On the map and on the defeat screen nothing is started; a button that was held there is blocked until it is released.

**Spectator.** The world surface now takes the mouse for a player without a survivor, but `TakeAction` gives him only the map. Without a host the map stays closed (`_connected`). His card lies over the surface and keeps its clicks. In a lost run the surface ignores the mouse again.

#### 5. Questions and suggestions

- `dev` has the cause of R4-L02-01 too: with Interact on Enter, Enter closes the camp window and does not press the focused button. This phase does not touch that. Somebody can decide on `dev` whether the page should refuse menu keys for the actions that also work in panels. That would repair all places at once.
- `RunMenu_CloseFromEveryPage_LeavesNothingOpen` says "every page" but does not have the controls page. The important part, that closing ends the waiting of a field, is tested in `ControlsPage_Escape_CancelsThenGoesBack`, so nothing is unprotected.
- No test without a window joins "the card comes up between press and release" with the new click. The logic of the point is tested (`OutcomeCardTests`), the way into `PointerRelease` is not. A window row of 08-42 could do it: hold the button on food, let the victory come, release.
- Three comments still name the shipped keys: `CampaignWorkspace.cs:76` ("a fresh E"), `FoundationCampWindow.cs:26` ("Routes E, I and Escape") and `FoundationBagWorkspace.cs:7` ("a window opened with E").

#### 6. Checks

| Check | Result |
| --- | --- |
| Built tests, 13 classes: `CampaignHudTests`, `OutcomeCardTests`, `MapControlTests`, `ControlBindingsTests`, `ControlsPageModelTests`, `ControlSettingsTests`, `RunMenuModelTests`, `SurvivorsInventoryClickTests`, `SurvivorsInventoryInteractionTests`, `SurvivorsStashTests`, `WorldInputPolicyTests`, `CampaignSurfaceTests`, `RallyPromptTests` | 181 passed, 0 failed |
| Own Node script: lines of base, both parents and result for 31 files | 18 files without any difference; the others are explained in section 3 |
| Files that `dev` changed and the merge did not take | None |
| Search for removed names (`NoExternal`, `NotStash`, `MouseHeld`, `OpenLeave`) | No use left; only the name of one test still has the word `MouseHeld` |

**Proved** by reading both sides, by the script or by the tests: sections 2 and 3, and the rules named in section 4.

**Assumed**, because no engine ran: that Godot gives the mouse to the last child under the pointer and that a panel with the filter `Stop` takes every mouse button. Section 4 depends on both.

**Not looked at:** the generated JSON files (L01), the layout of the page, listening for a key and the window drivers (L03), and every picture.

## Review round 4, lane L03: the map key, the texts that name a key, the window drivers

- Commit: `bc97a946` (HEAD `cb7ac1e1` changes only `.planning/`). Base: `cf1eecf0`; older merge base `f52d3ca0`.
- Result: 2 findings, both P3. No step of a window row was found that stops working because of the merge.
- Proof: I read the code, ran built tests and measured texts. No engine and no game window ran. Both findings are confirmed by reading the code only; nobody pressed the keys in a running game.

Short names: `F/` is `src/godot-game/game/foundation/`, `V/` is `src/godot-game/tests/verification/`, `S/` is `src/godot-game/tests/scenarios/`.

#### What was read

- Rules: specification 13.2 (key table) and 17.10, decision U-103, section 13 of the merge notes, the places in the UI specification about the hint and the map.
- Diffs of `1b76ff88` and `b4cb0540`: complete.
- Game code, complete: `F/controls/*.cs`, `F/world/FoundationWorldInput.cs`, `F/world/FoundationInput.cs`, `F/FoundationRoot.cs`, `F/RootScene.cs`, `F/RootCampaign.cs`, `F/RootPlaces.cs`, `F/campaign/CampaignWorkspace.cs`, `F/campaign/ViewPlaces.cs`, `MapWindow.cs`, `MapBody.cs`, `RallyPanel.cs`, `OutcomeCard.cs`, `DefeatScreen.cs`, the controls page and in-run menu files in `F/menu/`, `F/inventory/InventoryPanePointer.cs`, `FoundationBagWorkspace.cs`, `FoundationInventoryWorkspace.cs`, `F/camp/tabs/FoundationCampWindow.cs`, `CampNotice.cs`, `F/hud/HudPaneActions.cs`.
- Drivers, complete: `campaign-window.cjs`, `campaign-solo.cjs`, `campaign-lan.cjs`, `survivors-rendered.cjs`, `tools/gameplay-checks/rendered.cjs`, `run-menu.cjs`, `menu-navigation.cjs`, `tools/game-tests/headless.cjs`.

Not read completely:

| File | Reason |
| --- | --- |
| `F/hud/HudRunScene.cs` | Only the parts for the hint, the capture reason and the layout |
| `F/campaign/surfaces/SurfaceContext.cs` | Only its diff |
| `F/inventory/InventoryInputRules.cs` | Only the branches of a press and a click |
| `S/camp-solo.cjs`, `survivors-solo.cjs`, `survivors-lan.cjs` | Only the steps that click items, press Ctrl or Shift, or read the hint; not the first 150 lines of `survivors-solo.cjs` |
| `S/camp-lan.cjs`, the headless and inspection drivers | Only searched for keys, clicks and profile folders |
| `V/MapControlTests.cs`, `ControlBindingsTests.cs`, `ControlSettingsTests.cs` | Only the diff and single places |
| `tools/lan-checks/network.cjs` | Only the start of a game process |

#### Findings

##### R4-L03-01 (P3): a menu key that is given to Interact, Inventory or Map stops working in the open surfaces

- **Place:** `F/world/FoundationWorldInput.cs:207` and `:337`. The surfaces answer in `F/campaign/CampaignWorkspace.cs:18-37`.
- **Condition:** Interact, Inventory or Map has Enter, keypad Enter, Space, Tab or an arrow key. The controls page allows this; only Escape is refused (`ControlButton`).
- **Steps in the code:**
  1. `DefeatScreen.Route` lets its own keys through (list `_own`: Tab, arrows, Enter, keypad Enter, Space).
  2. `FoundationRoot._Input` (line 101) then calls `HandleKey`. It finds the world action of the key and gives the command to `CampaignWorkspace.Handle`.
  3. In a lost run `Handle` returns true at once. The root marks the event as handled, so the button with the focus never gets the key.
- **Consequence:**
  - Defeat screen: with Map on Enter, Enter does not press New run or Main menu. With Map on Tab, Tab does not move between them.
  - Open map: with Interact on Enter, Enter does not press Close map.
  - Camp window and inventory: with Map on Tab, Tab no longer moves the focus, although the map cannot open there.
  - A player who watches the others: with Map on Enter, Enter opens the map instead of pressing Respawn.
  - The mouse still works everywhere. The in-run menu is not affected, because it takes the keys first.
- **Rule:** specification 17.10: "Fixed inputs. Escape, the keys inside menus, plain clicks and drags, and the right-click menu cannot be changed."
- **New in this phase:** the action Map, the map window and the defeat screen. For Interact and Inventory in the inventory and the camp window, `dev` has the same behaviour.
- **State:** confirmed by reading. No test covers it. A headless step would prove it in the game: give Map the key Enter, lose the run, press Enter.
- **Repair idea:** while a surface is open, `HandleKey` leaves the menu keys to the surface, except when the key closes the map that is open. The final `CapturesWorld == true` in line 337 must follow the same rule, or the key is still taken. The spectator card needs its own decision, because the world is open there.

##### R4-L03-02 (P3): "Close the map first" can name a mouse button that does not close the map

- **Place:** `F/RootScene.cs:157` with `F/RootCampaign.cs` (`CaptureReason`). `ControlNames.InText` puts in the first button of the action (`ControlBinding.First` is the first field, or the second one when the first is empty).
- **Condition:** the first field of Map holds a mouse button, for example Middle mouse, with M in the second field or with no key at all. The player opens the map and points at the disabled **Open inventory** button.
- **Consequence:** the tooltip and its accessibility text say "Close the map first (Middle mouse)." That button does nothing while the map is open: `FoundationWorldInput.Click` takes a world action from the mouse only while no window is open. M would close the map, but the text does not name it.
- **Rule:** specification 17.10: "The texts on the screen that name a key show the current one", and "A mouse button given to a world action works only while no window is open."
- **State:** confirmed by reading. `MapControlTests` (line 118) checks this text only with the key K.
- **Repair idea:** for this text, name the first field that holds a key. Without a key, name no button.

#### Answers to the questions of the lane

**Does each place read or name the right button?** Yes, except for the two findings.

- The catalog texts with "(E)", "(I)", "(M)", "press E", "press M" and "E: " all go through `InText`. No text gets two replacements.
- The open map writes its note again when the key gets another name. The rally prompt gets its name in each frame.
- With no button the texts name none.
- Two actions cannot share the button of the map: a new assignment takes it away from the other one.

**An old or a damaged controls file?** Right. An old file gives the map M when M is free; otherwise the map has no button and the page says so. A damaged file gives the defaults. Tests cover this.

**Listening while M, E or Escape is pressed?** Right. The menu takes the raw event first. M and E are captured, and Escape cancels. A key that is still held when the page closes does nothing until it is released.

**The page with one more row at 1280x720?** The rows scroll, so the new row only makes the list longer. Long button names are cut with an ellipsis. This comes from the code; nobody has looked at a picture of it.

**The world hint?** The longer line costs no extra line at the shipped keys. I measured it with `LiberationSans.ttf` at 16 px and a width of 282 px:

| Second line | Now | Before the merge | `dev` text |
| --- | --- | --- | --- |
| "Main building in reach (E). Safe to rest." | 3 lines | 3 | 3 |
| "Main building in reach (E). Rest is unsafe with an enemy nearby." | 4 lines | 4 | 4 |

- Four lines are the 97 px that the window rows allow.
- With long button names in the move fields the hint has five lines. The card and the transfer notice follow its height in the code.
- The line breaks are my own calculation, not those of the engine.

**Do the window drivers still do the right things?** I found no step that changes its meaning.

- No row does a plain left click on food or on a container. They use the right-click menu, a drag, or Ctrl + click with an open stash.
- Ctrl + click on a stash item still puts it into the carried storage first. In `campaign.solo.portal` the club therefore goes there as long as the storage has room for it. I did not work out the free cells.
- The left click after "Move quantity" in `survivors.solo.inventory` still places the split part.
- The focus order of the start menu (Host, Join, Quit) fits `rendered.quit`. The order of the in-run menu fits `run-menu.cjs`.
- `campaign-lan.cjs` uses keys, its own buttons and the camp window, and no item clicks.

**Can a controls file of the user reach a test run?** Not through the drivers that I checked. `rendered.cjs` and `network.cjs` set `KZ_PROFILE_ROOT` and the user data folders to the folder of the run. `headless.cjs` sets its own user data folders. No window row changes the controls, so nothing passes from one row to the next in one process.

#### Questions and suggestions (no findings)

1. "Close the camp first (I)" and "Close the site first (I)" have the fault of R4-L03-02 when Inventory has a mouse button first. It comes from `dev`. The same repair could cover all three texts.
2. The recorded draws in `S/campaign-window/draws.json` and one text in `camp-drivers.test.cjs:1581` still hold the older hint ("A / D or arrows"). The self-tests do not judge that part and pass. New recordings after the window rows would remove the difference.

#### Checks

| Check | Result |
| --- | --- |
| `MapControlTests`, `ControlBindingsTests`, `ControlSettingsTests`, `ControlsPageModelTests`, `RunMenuModelTests` on the built DLL of 01:42 | 38 passed, 0 failed |
| `node --test`: the four driver self-tests in `S/`, `tools/lan-checks/navigation.test.cjs`, `tools/gameplay-checks/*.test.cjs` | 871 passed, 0 failed |
| `validateResources` of `rendered.cjs`, called alone on the current sources | No error |
| Line count of the hint, own script `L03-try/measure.cjs` | See the table above |

Not run: the engine, the game, `check.cjs`, any window row. No tracked file was changed. The script `L03-try/measure.cjs` stays; there is no `bin` or `obj`.
