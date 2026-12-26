# Review round 6: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `e3532ad350303317e027230691a3d744dd74c778`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 6, lane L01: package 13

- Commit `e3532ad3`, scope `8f8e7ab4..e3532ad3` (5 commits, 13 files).
- Result: **1 finding, P3.** The result of R5-L01-01 is accepted. The second repair of the package (`fc9867a3`) leaves one way open in which the card still loses the focus.
- No engine and no game ran for this review. I read the records of a run that already existed.

Short names: `F/` is `src/godot-game/game/foundation/`, `S/` is `src/godot-game/tests/scenarios/`.

#### 1. What was read

- **The whole diff**, and completely: `FoundationInput`, `FoundationWorldInput`, `FoundationSpectatorPanel`, `SpectatorCardCover`, `SpectatorFocus`, `FoundationSpectator`, `SpectatorTeammate`, `FoundationRunMenu`, `CampaignWorkspace`, `RootScene`, `MenuKeyTests`.
- **In part:** `FoundationRoot`, `RootCampaign`, `MapWindow`, `DefeatScreen`, `RunMenuPanel`, `RunMenuModel`, `HudPaneActions`, `FoundationInventoryWorkspace`, `InventoryPaneMenu`, `FoundationCampWindow`, `FoundationDrawObserver`, `FoundationAutomation`, `SurvivorsUiStateTests`, `campaign-headless.cjs` (reset, controls page, defeat, exploration), `campaign-drivers.test.cjs`, `campaign-lan.cjs`, `campaign-window.cjs`, `survivors-lan.cjs`, `camp-solo.cjs`, `scenario-group.cjs`, `network.cjs`, `08-SCENARIOS.md` (changed lines), `08-UI-SPEC.md` and `06-UI-SPEC.md` (named lines), and the spectator panel of `dev`.

#### 2. The result of round 5

| Finding | Result | Proof |
| --- | --- | --- |
| R5-L01-01 (Map on Tab, a dead solo player cannot reach Respawn) | **Accepted** | `Focused` counts the card itself now (`F/hud/FoundationSpectatorPanel.cs:47-55`), so `Owner` gives the menu keys to the card. `Lead` sends each arrow from the card to Respawn (`F/hud/SpectatorCardCover.cs:27-36`), and Tab goes to the first button inside. `campaign.headless.defeat` passed on `a00de42f` (run `2918f319`; only one line of a page changed after it). Its evidence shows Map on Tab and Enter, and seven respawns: Tab, Down, Up, Left, Right, Tab once round, the arrows once round. The driver sends only `key` requests there |

The assumption of round 5 about the arrow keys is settled by the same run: each arrow leads from the card to Respawn now.

#### 3. Finding

##### R6-L01-01 (P3): The card still loses the focus for good when a teammate changes while the in-run menu is open

- **Place:** `F/hud/FoundationSpectatorPanel.cs:214-222` and `F/hud/SpectatorFocus.cs:12-15`, together with `F/menu/FoundationRunMenu.cs` (`Present`, `_returnTo`).
- **Condition:** a LAN run. A dead player has the focus on the row of a teammate. A click on the row, the usual way to follow somebody, puts it there.
- **Steps:**
  1. The player presses Escape. The in-run menu opens, takes the focus and remembers the row in `_returnTo`. The game goes on.
  2. Any teammate dies, takes a new survivor, leaves or joins. `DrawChoices` then removes **all** rows and builds new ones, also the row of a teammate who did not change.
  3. In that moment the focus is on the menu, so `focused` is false. Nothing remembers that the card had it.
  4. The player closes the menu. `_returnTo` is gone from the tree, so `Present` gives the focus to nobody.
  5. In the next frames `entering`, `returned` and `focused` are all false. `Chooses` stays false until the player lives again or the connection comes back.
- **The same way by the victory card:** its Main menu button opens the leave question over the card, and Stay closes it.
- **Consequence:** Tab, the arrows, Enter and Space reach no button of the card, also with the shipped keys. With Map on Tab, the next Tab opens the map, which is the fault of R5-L01-01 again. Opening and closing the map or the menu does not help, because nobody had the focus before. The keyboard cannot reach Respawn; a mouse click on the card helps.
- **Rule:** specification 17.10, "Fixed inputs", and U-104: the menu keys work the card of a player who watches. `06-UI-SPEC.md`, input rules: the focus returns to a valid control when a child closes. The summary of `Chooses` promises this too: "while the card shows or while a screen covers it".
- **Is it older?** `dev` loses the focus here too. I report it as a finding because `fc9867a3` repairs exactly this fault ("same fault, another way into it") and changes the rule and its text, and this way is missing.
- **Why no test sees it:** `SpectatorCard_AfterACover_IsNeverWithoutItsFocus` has the row `(false, false, false, false)`: "a card without the focus takes none". That is the state after step 4. No live row removes a teammate row that has the focus.
- **State:** confirmed by the code, and the built test shows that `Chooses` answers false for this state. **Not run:** the steps in the game.
- **Repair:** do not ask who had the focus. A shown card gets it when nobody has it. While the menu is open the menu has it, so the card takes nothing away.

  ```csharp
  // SpectatorFocus
  internal static bool Chooses(bool entering, bool shown, bool held)
  {
      return entering || shown && !held;
  }

  // FoundationSpectatorPanel.Draw
  DrawChoices();
  if (SpectatorFocus.Chooses(entering: entering, shown: _card.Visible,
          held: _root.GetViewport().GuiGetFocusOwner() is not null))
  ```

  Then `focused` in `Draw` and the value `returned` of `Reveal` are not needed any more. I found no state in which a shown card should stay without the focus: the victory card, the HUD and the transfer notice never take it, and the map and the defeat screen hide the card.
- **Test:** turn the named case of the unit test round. In a headless LAN row: put the focus of a dead player on a teammate row, press Escape, let another player die or respawn, press Escape, and reach Respawn with keys alone. This also proves `fc9867a3`, which has no live test today.

#### 4. Answers to the questions

**Can the focus get lost, or stay on something hidden or disabled?**

- Lost: only as in R6-L01-01. The other ways are closed. A row that goes away while the card shows or while the map covers it gives the focus to the first control.
- Hidden: no. `Reveal` takes the focus away before the card hides, and `Focused` asks whether the card is visible.
- Disabled: yes, and that is fine. Respawn is disabled for the first second and after a request, and keeps the focus. It works as soon as it is active again.

**Tab with no teammates while Respawn is not active.** Tab goes to the disabled Respawn, then to Previous and Next (both disabled), then round to Respawn. It never comes back to the card. Shift + Tab goes from the card to the last button.

**A disabled button as a neighbour.** The buttons of the card take the focus ring from the theme (`StyleTheme`), which Godot draws over a disabled button too. Enter and Space on it do nothing: Godot stops at a disabled button, and `PressFocused` works only outside a run. Only the card itself shows no ring, as on `dev`; the first Tab or arrow makes the place visible.

**Every order**

| Order | Result |
| --- | --- |
| Death alone | The card waits with the focus. Tab or an arrow goes to Respawn. An early Enter does nothing |
| Death with teammates | Next teammate gets the focus, as before |
| A teammate leaves, dies or respawns while his row has the focus | The first control gets it: Respawn when it is active, else Next, else the card. See suggestion 1 |
| The same while the in-run menu is open | **R6-L01-01** |
| Respawn becomes active | The focus does not move, which is right |
| Map opened and closed while dead | `RootCampaign` hides the map at once, so its button does not hold the focus when the card comes back. The same button gets it again |
| Victory card beside the card | It takes no focus |
| Defeat while dead | The card hides and gives the focus up. The defeat screen takes it after its 500 ms |
| Host lost while dead | The card hides. After the return it counts as new and chooses again |
| Death with an open inventory or menu | The inventory forgets its opener before it closes, so it does not take the focus back. The menu keeps the focus and gives it to the card when it closes |
| Respawn and die again | The card starts new each time; the row does it seven times |

**A held key.** A key that was down at the death is blocked until its release, so a held arrow does not run through the buttons.

**Older tests, judges and window drivers.** None expects the old focus mode or the old order.

- The draw records call only buttons and text fields "interactive", so the card never counted. No record holds the focus mode.
- `survivors-lan.cjs`, `survivors-solo.cjs` and `camp-solo.cjs` press the card with the mouse and never ask for its focus. While a teammate of the host leaves and joins, no key goes to the window of the host, so the focus on Respawn presses nothing.
- `campaign-lan.cjs` compares the button with the focus before and after the map. The host dies with living teammates, so it is Next teammate both times.
- The Tab round of `camp-solo.cjs` runs in the camp window, where the card is hidden.
- The new word `menu page` of `surfaceOf` changes nothing for the window drivers: the two places that wait for `menu` already ask for a closed menu.

**The driver.**

- The steps prove what the page says. A wrong place of the focus fails, because Enter on a disabled button gives no successor. An open map fails too. The list of ways at the end makes sure that none was left out.
- They use no `focus` request between the death and the respawn. The driver still uses one to leave the defeat screen and to open the controls page, and the comments say so.
- The reset is complete. `changedKeys` is set before the first step, so a failure inside the controls page counts too. It closes the page first, also when a field waits for a key, and then gives the buttons back.
- It does nothing for a row that did not fail, because the good end clears `changedKeys`. Run `2918f319` shows the next two rows passing in the same process.

**`08-SCENARIOS.md`** is right in the changed rows, and the sentence that round 5 named is repaired. The allowances follow their rule: 1.4 × 49.8 s = 69.7 s gives 70 s, and 1.4 × 39.7 s = 55.6 s gives 60 s. The recorded pass of the victory row is 39,723 ms.

#### 5. Questions and suggestions (no findings)

1. **The focus can jump to Respawn although the row is still wanted.** The rows are also built again when another teammate changes. The focus then goes from the row of a living teammate to Respawn, and an Enter or Space in that moment takes a survivor. Before package 13 the same key did nothing. The time for such a slip is short, so I do not call it a fault. It is easy to avoid: give the focus to the new row of the same teammate, and else to Next teammate while there is one.
2. The commit text of `fc9867a3` and the table in `08-REVIEW.md` say correctly that only the first repair has a live test. The test of R6-L01-01 would close this.

#### 6. Checks

| Check | Result |
| --- | --- |
| Built tests: `MenuKeyTests` | 9 passed, 0 failed |
| Built tests: `SurvivorsUiStateTests` | 18 passed, 0 failed |
| `node --test campaign-drivers.test.cjs` | 138 passed, 0 failed |
| `node --test campaign-window.test.cjs`, only the tests of the spectator card, the reset and the limits | 4 passed, 0 failed |
| Records of run `2918f319` (`a00de42f`, clean) | Defeat, victory and exploration passed in one process: 39.9 s, 39.7 s, 18.3 s. Eight deaths begin with `CanRespawn false`; seven end with a respawn. The buttons were Map M, then Tab with Enter, and M alone at the end |

**Not looked at:** the game in a window, pictures of the focus ring on a disabled button, a screen reader, and the LAN rows. What I say about Godot itself (the order of Tab, disabled buttons, the ring) comes from my knowledge of the engine. The recorded run confirms the order of Tab and of the arrows, but not the ring.

I wrote no experiment, so there is nothing to delete.
