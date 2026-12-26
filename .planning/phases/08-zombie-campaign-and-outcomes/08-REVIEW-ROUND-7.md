# Review round 7: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `115872090f98d36a011a00ff1d1e56d2da4ebf83`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 7, lane L01: package 14

- Commit `11587209`, scope `e3532ad3..11587209` (4 commits, 15 files).
- Result: **no finding.** The result of R6-L01-01 is accepted. The rule "a shown card takes the focus when nobody has it" is the right design, and it is simpler than the code before it.
- I started no engine and no game. I read the records of two runs that already existed.

Short names: `F/` is `src/godot-game/game/foundation/`, `S/` is `src/godot-game/tests/scenarios/`.

#### 1. What was read

- **The whole diff**, and completely: `FoundationSpectatorPanel`, `SpectatorCardCover`, `SpectatorFocus`, `SpectatorRows`, `FoundationInput`, `FoundationWorldInput`, `FoundationRunMenu`, `FoundationSpectator`, `SpectatorTeammate`, `FoundationRoot`, `RootScene`, `RootCampaign`.
- **In part:** `CampaignWorkspace`, `RunMenuPanel`, `DefeatScreen`, `MapWindow`, `MapStrip`, `HudPaneActions`, `FoundationInventoryWorkspace`, `InventoryPaneMenu`, `FoundationCampWindow`, `CampTabLayer`, `FoundationSitePanel`, `FoundationMenu`, `MenuBrowserPane`, `ControlBindings`, `FoundationCoordinator`, `RunSuccession`, `FoundationAutomation`, `MenuKeyTests`, `SurvivorsUiStateTests`, `campaign-headless-lan.cjs` (new helpers and the exploration row), `campaign-headless.cjs`, `campaign-lan.cjs`, `campaign-window.cjs`, `survivors-lan.cjs`, `survivors-solo.cjs`, `survivors-headless.cjs`, `camp-solo.cjs`, `camp-headless-lan.cjs`, `headless.cjs`, `08-SCENARIOS.md`, `06-UI-SPEC.md` and the commits `8db1fd8a` and `e3532ad3`.
- I searched every `GrabFocus`, `ReleaseFocus` and `FocusMode` of the game, and every reader of the names on the card.

#### 2. The results of the earlier rounds

| Finding | Result | Proof |
| --- | --- | --- |
| R6-L01-01 (the card loses the focus when a teammate changes behind the in-run menu) | **Accepted** | `F/hud/FoundationSpectatorPanel.cs`, end of `Draw`: a visible card takes the focus when `GuiGetFocusOwner` is null. It asks nothing about the time before, so it does not matter which way the focus was lost. The record of run `b1e31dd1` (commit `11587209`, clean) shows the steps of the finding: guest-3 opens the menu, guest-1 dies and guest-2 has a new survivor, the menu closes, and Enter follows the host. That is what Next teammate does, so the focus was there |
| R5-L01-01 (Map on Tab, a dead solo player cannot reach Respawn) | Still good | `Lead` is unchanged and `Focused` still counts the card itself. `campaign.headless.defeat` passed on `11587209` (run `5db3a1ae`, 39.4 s) with Map on Tab and Enter |
| R4-L02-01 and R4-L03-01 (menu keys dead on the defeat screen, the map and the card) | Still good | The code of `Owner` is unchanged; only the text of its parameter changed. `MenuKeyTests` pass, and the defeat row presses these keys |
| Commit `8db1fd8a` (a teammate leaves while the map covers the card) | Still good, now without its own rule | `TakeLast` gives null for a row that left the tree, because `IsVisibleInTree` is false for a node outside the tree (documentation of the engine). Then Next teammate gets the focus, or the card. This way has no live step; see suggestion 2 |

#### 3. Findings

None.

#### 4. Answers to the questions

##### Is the rule true in every state, and does the card take the focus from somebody who needs it?

It never takes it from somebody, because it acts only when nobody has it. The states where another surface shows and nobody has the focus are these:

| State | Result |
| --- | --- |
| In-run menu opens | `Present` gives the focus to its entry in the same input event. Until the next frame there is no gap |
| In-run menu open, any page | Each frame `RunMenuPanel.Show` gives the focus to its target when the target has lost it. A change of the page does this in the same call. While a field waits for a key, the field has the focus |
| In-run menu closes | `Present` gives the focus back to the control from before when it still shows. Otherwise the card takes it with the next frame |
| Menu closes and opens in the same frame | The menu has the focus before the card draws. The card takes nothing |
| Leave question of the victory card | `TakeRequest` opens it before `ShowWorld` draws the card in the same frame |
| Victory card | Its buttons have the focus mode None, so it needs no focus. A click on it changes no focus |
| Map opens | `Covered` is set before the card draws. The card hides and gives up the focus, then the map takes it |
| Map closes | The map hides at once. With the next frame the card gives the focus to the same button as before |
| Defeat | In the first frame the card can still show. In the next one it is covered and gives up the focus. The defeat screen takes it after its 500 ms and uses up all keys until then |
| Death with an open inventory, camp window or menu | The panel has the focus while the card draws, then it closes and gives it to nobody. The card takes it one frame later. The records show it for inventory, map and menu |
| Host lost | `State.Visible` is false, so the card hides and forgets its control. It starts new when the connection is back |
| Guest who joins | The browser has the focus in the first frame of the world and hides after it. The card takes it in the second frame |
| Start menu | `Reset` hides the card before Start gets the focus. Without a session nothing draws the card |
| Exit of the game | `Draw` runs with an empty state: the card is hidden, so the rule answers false. The root still has its viewport there, and the rows leave the container as before |
| Window without focus | Godot keeps the control with the focus. The card changes nothing |

No other control can keep the focus beside a shown card for more than one frame. **Open inventory** is the only button of the HUD that can have it, and `ShowRow` takes it away when the player dies.

##### Can it take the focus in a loop, or from a text field or a popup? What does it cost?

- No loop. After the first `GrabFocus` somebody has the focus. Next teammate is always visible and can always take it while the card shows. A disabled button can hold it too. The only other place that takes the focus every frame is the open in-run menu, and then the rule answers false.
- No text field and no popup: they exist only in the inventory, the camp window and the browser, and those have the focus while they are open.
- Cost per frame: one question for the focus, one short comparison of at most three rows, and the marking of the rows, which the old code did too. From the first death on this runs in every frame of the run, also while the player lives. That is small.

##### `SpectatorRows`

| Case | Result |
| --- | --- |
| A slot is used again by another player | The binding is another one. The old row leaves the container before the new one comes, so the name `Teammate_2` is free again |
| Two players with the same name | The key has binding, survivor, slot and name. The names alone may be equal |
| A teammate changes his survivor or his name | A new row. The focus goes to Next teammate, as the page and U-106 say |
| Order | Each step puts one row to its place and does not move the rows before it, so the order is right for every change |
| List and children in step | `_displayed` is gone. Each change of `_rows` changes the container in the same step, and nobody else adds children there. My script made 200,000 random changes: always the same order, never a name that was taken |
| Freed nodes | A removed row leaves the list and the tree at once. `TakeLast` and the in-run menu ask whether it still exists and shows |
| Handler with an old teammate | A kept row has the same values as the teammate in the state, and `Follow` asks for exactly these values. A row with old values is not on the card any more |
| Marking | Every row is marked again with each draw, so a kept row loses its mark when somebody else is followed |
| A press removes its own row | Not possible. The list of teammates changes only in `Observe`, not in a press |

##### Which key can still do something by accident?

- **Take a survivor:** only when the player put the focus on Respawn himself. This also holds after the map or the menu, which give the focus back to Respawn. No lost focus and no death leads there.
- **A key that is down while the card takes the focus** presses nothing: a button works only when the press and the release both reach it, and `_blocked` holds a key until its release.
- **Space for a jump at the moment of the death** follows a teammate at most.
- **Between a closing menu and the next frame** `Focused` is true although nobody has the focus. So Tab or Enter opens no map; it does nothing.
- **Between a closing map and the next frame** the card is still hidden, so a second press of the map key opens the map again. It must be a new press within one frame. This is harmless.
- A player who watches has no other action of the world than the map.

##### Odd keys

- There is no state in which he can reach Respawn neither with the keyboard nor open the map. With a menu key on Map, the card always gets that key, and Tab or an arrow leads to Respawn.
- If Map has **only** menu keys, he cannot open the map with the keyboard while he watches. U-104 decides this. The page still allows a second key or a mouse button for it.
- Interact and Inventory do nothing for him on any key.

##### Older tests, judges and window drivers

I found no wrong expectation.

- The names of the rows are the same (`Teammate_<slot>`), and so is their order (by slot). `choicesMatch` in `survivors-lan.cjs` sorts by the place on the screen.
- In a window row, the first focus after a death was Next teammate before too, because Respawn is not active in the first second. So U-106 changes no picture there.
- `survivors-lan.cjs`, `survivors-solo.cjs`, `camp-solo.cjs` and `campaign-lan.cjs` press the card with the mouse. None asks for the focus on Respawn, and none sends Enter, Space, Tab or an arrow to a dead player.
- `campaign-lan.cjs` compares the button with the focus before and after the map. Both times it is Next teammate.
- `headless.cjs`, `camp-headless-lan.cjs`, `survivors-headless.cjs` and `campaign-headless.cjs` ask for the focus on Respawn themselves, then press Enter.
- `survivors-drivers.test.cjs` reads the source of the panel with patterns. All its 198 tests pass.

##### The live steps

- **They prove what they say.** Before each Enter the followed teammate is nobody or another one, so an Enter without effect fails. A focus on Respawn would take a survivor and fail too. Next teammate follows the host, and the kept row follows guest-1, so the two answers differ. I compared the page with the record of `b1e31dd1`, and every step is there.
- **The steps cannot tell** who had the focus in the frames between, and they need not.
- **The change of the roles is harmless.** For the fall of the far portal the row still has a dead player (guest-2) and three living ones. The checks after the steps compare all four peers and do not ask who is dead. The row ends at 202,221 ms, before its limit of 300,000 ms and before the first night at 600,000 ms.
- **The allowance** follows the rule: 1.4 × 92.2 s = 129.1 s gives 130 s. The sum is right: 120 + 5 × 40 + 160 + 100 + 60 + 80 + 130 = 850 s. A unit test compares both with the page.
- **The text about 92.2 s is honest.** It names both parts and says that no pass took that long. Whole passes with the steps are faster (78.4 s in the page, 78.1 s in the record that I have). In that record the steps take about 10 s. The record of the pass with 81.7 s is not in the folder any more, so I could not check this number.

##### The change of the test project

Needed and harmless. The test project compiles the files of the game without Godot, and `SpectatorRows` uses Godot types, like its two neighbours in the same line. So no C# test covers it; the LAN row does.

##### Is the design right?

Yes. One rule replaces the special cases for a death, a cover and a lost row, and the two members `_entered` and `_displayed` are gone. I see no simpler rule that keeps the button from before the map.

#### 5. Questions and suggestions (no findings)

1. **An old sentence in a test.** The summary of `MenuKey_SpectatorCard_PressesItsButton` (`src/godot-game/tests/verification/MenuKeyTests.cs:66-69`) still says that the card gets the menu keys "while the card or one of its buttons has the focus", and that a menu key without that focus opens the map. Since this package the card also gets them when nobody has the focus. The same sentence was corrected in `FoundationInput` and `FoundationWorldInput`. The test itself is right. The next change of this file can repair the sentence.
2. The way of commit `8db1fd8a` (the row goes away while the **map** covers the card) has no live step, and the unit test does not name it any more. The code for it is the same as after the menu, so I do not ask for a step.

#### 6. Checks

| Check | Result |
| --- | --- |
| Built tests: `SurvivorsUiStateTests` and `MenuKeyTests` | 30 passed, 0 failed |
| `node --test campaign-drivers.test.cjs` | 138 passed, 0 failed |
| `node --test campaign-window.test.cjs`, only the tests of the spectator, the reset and the limits | 15 passed, 0 failed |
| `node --test survivors-drivers.test.cjs` | 198 passed, 0 failed |
| Own script `rows.cjs`: the steps of `SpectatorRows.Show` with 200,000 random lists | Always the right order, no name taken |
| Own script `trace.cjs`: every change of the three guests in run `b1e31dd1` | As the page says. Four deaths of guests and three respawns after them |
| Records of `11587209`, not started by me: strict build, repository checks, defeat row, exploration row | All passed, from a clean tree |

**Proved** by the code, the tests or the records: sections 2 and 4, as far as they do not depend on the engine.

**Assumed**, because no engine ran for me: that Godot takes the focus from a control that hides or leaves the tree, that a button needs its press and its release, and that a click on a control without focus mode moves no focus. The recorded runs agree with the first one.

**Not looked at:** the game in a window, and pictures. The failing runs with the old code that the commit text names were not in the folder, so I did not check them.

The experiments are two Node scripts in `.local/temp/review-round-7/L01-try/`. They have no `bin` and no `obj`. No tracked file changed.
