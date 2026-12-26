# Review round 5: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `8f8e7ab4c48e5688093004e1c10bc7d2ce05b71b`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 5, lane L01: package 12

- Commit `8f8e7ab4`, scope `d5c73dfd..8f8e7ab4` (4 commits, 19 files).
- Result: **1 finding, P3.** One of the two results is accepted. The other one is right for every screen, but not complete for the card of a dead solo player.
- No engine and no game ran for this review.

Short names: `F/` is `src/godot-game/game/foundation/`, `S/` is `src/godot-game/tests/scenarios/`.

#### 1. What was read

- **The whole diff**, and completely: `FoundationInput`, `FoundationWorldInput`, `FoundationRoot`, `RootScene`, `RootCampaign`, `CampaignWorkspace`, `DefeatScreen`, `MapWindow`, `OutcomeCard`, `FoundationSpectatorPanel`, `SpectatorCardCover`, `SpectatorFocus`, `FoundationBagWorkspace`, `FoundationRunMenu`, `RunMenuModel`, `ControlsPageModel`, `ControlBindings`, `ControlButton`, `ControlNames`, `ControlCopy`, `ControlInput`, `ControlSettings`, `InventoryPaneHold`, `MenuKeyTests`.
- **In part:** `FoundationSpectator`, `FoundationCampWindow`, `FoundationCampInteraction`, `FoundationInventoryWorkspace`, `InventoryPanePointer`, `RallyPanel`, `OutcomeState`, `FoundationAutomation`, `campaign-headless.cjs` (defeat row, reset, close, exploration), `scenario-group.cjs`, `08-SCENARIOS.md` (changed row), `08-UI-SPEC.md` (named lines).

#### 2. The two results of round 4

| Finding | Result | Proof |
| --- | --- | --- |
| R4-L02-01 (defeat screen, open map) | **Accepted** | `HandleKey` asks `FoundationInput.Owner` before it looks for an action. While a screen is open, a menu key gives `Screen`, so `HandleKey` returns false and the button with the focus gets the key. Tests: `MenuKey_OpenScreen_BelongsToTheScreen` (defeat, map, panel, all 8 keys, all 3 actions) and the steps of `campaign.headless.defeat` |
| R4-L03-01 (same fault, also panels and the card of a watching player) | **Accepted for the defeat screen, the map, the panels and a card whose button has the focus. Not complete for a card that has the focus itself** | See R5-L01-01 |
| R4-L03-02 (closing text names a mouse button) | **Accepted** | `RootScene.cs:158` uses `InClosingText`, and `ControlBindings.Closing` takes the first key that closes. Test: `MapButton_ClosingTexts_NameAKeyThatCloses` |

#### 3. Finding

##### R5-L01-01 (P3): With Map on Tab, a dead solo player cannot reach Respawn with Tab

- **Place:** `F/hud/FoundationSpectatorPanel.cs:44-52` (`Focused`), with `:212-217` (first focus) and `F/FoundationInput.cs:63-70`.
- **Condition:** Map has the Tab key. The player dies in a solo run, or in a LAN run when no other player has a living survivor.
- **Steps:**
  1. In the first frame after the death the state is "Respawn available shortly", so `CanRespawn` is false. There are no teammates.
  2. `Draw` then gives the first focus to the card itself (`State.CanRespawn ? _respawn : State.Teammates.IsEmpty ? _card : _next`). The card is a `Panel`, not a button.
  3. About one second later Respawn becomes active. Nothing moves the focus to it: `SpectatorFocus.Chooses` acts only when the card appears or comes back without a focus.
  4. The player presses Tab to go to Respawn. `Focused` asks for a `Button`, so it is false. `Owner` gives `World`, and Tab opens the map.
  5. When the map closes, `SpectatorCardCover` gives the focus back to the card. The next Tab opens the map again.
- **Consequence:** Tab, which moves the focus with every other setting, never reaches Respawn. The arrow keys probably do not help, because Godot looks for a neighbour outside the edge of the control with the focus, and Respawn lies inside the card. Then only the mouse can press Respawn. In solo this happens at every death, and Tab is a usual choice for a map. With the shipped keys nothing is wrong.
- **Rule:** specification 17.10, "Fixed inputs": the keys inside menus cannot be changed. U-104 wants the menu keys to work the card of a player who watches.
- **Why no test sees it:** `MenuKey_SpectatorCard_PressesItsButton` gets `card` as a plain value and does not ask where it comes from. The headless row puts the focus on Respawn itself (`network.activate` sends `focus` first) and gives Map the Enter key, not Tab.
- **State:** confirmed for steps 1 to 5 by the code. Recorded solo frames of `campaign.headless.defeat` (run `1f307e0c`) show step 1: frame 2162 has `Visible true, CanRespawn false`, 0 teammates, "Respawn available shortly"; frame 2174 has `CanRespawn true`. My small program gives for Map on Tab without a button: owner `World`, action `Map`. **Assumed:** that the arrow keys do not go from the card to its inner button.
- **Repair:** count the card itself too.

  ```csharp
  return _root.GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree()
          && _card is { } card && (focus == card || card.IsAncestorOf(node: focus));
  ```

  The summary of `Focused`, the text of `Owner` and the comment in `FoundationWorldInput` then say "the card or one of its buttons". With this repair a map key that is also a menu key does not open the map while the card has the focus. That is already so today when a button has the focus.
- **Test:** in the headless row, give Map the Tab key, die, wait for `CanRespawn`, press Tab and Enter without a `focus` request, and expect the successor.

#### 4. Answers to the questions

**Did the shipped keys change for a player?** Only in one good way. I ran 4,000 random orders (519,895 key events) through a model of the input path, once with the old and once with the new `FoundationInput`.

- The only difference: the automatic repeats of a menu key that was already down when the screen changed are used up now. Before, a held arrow key could run through the buttons of the new screen.
- State of the screens, walking direction and jumps were the same in every step.
- Space, E, I, M, Escape, Tab and Enter in a text or quantity field go the same way as before. The in-run menu and the controls page take their keys before this code.

**Did a wanted behaviour of `dev` change?** Yes, one, and it is right by 17.10. Tab on Inventory opens the inventory, and then Tab moves the focus and does not close it. Escape closes every window, and a second normal key of Inventory does too. U-104 names this decision.

**Orders of open screens**

| Order | Result |
| --- | --- |
| Map over a panel | Not possible; `Handle` uses the command up |
| Victory card over a panel | The card has no focus, so the panel keeps the menu keys |
| Defeat over a panel or the map | The world stays covered, and the defeat screen gets the menu keys after its 500 ms |
| Spectator with the map open | The card is hidden. The key of the map closes it, other menu keys press Close map |
| Spectator, connection lost | Card and map close, and the map cannot open |
| Rally prompt | It has no focus, so a menu key on Interact works as in the open world |

**A held key.** Nothing starts twice, and nothing stays blocked. `SetScreen` blocks what is down. The release clears it, and `_input.Release` in each frame clears a key whose release was lost. In the model, 32,000 fresh presses after random orders with random menu keys on Interact, Inventory, Map, Move left and Jump gave no wrong owner. Arrow keys on Move do not hang: after a window closes, a direction needs a new press, as before.

**After a respawn** every key works again. The new survivor clears the held keys as before, and a key that is still down works after its release.

**The texts.** First or second field, only a mouse button, only a menu key and no button at all are right. Without a key the text is "Close the map first.", which is correct English. The other texts (`InText`) speak about the open world, where a mouse button works, so they are right as they are.

**The new steps of the row**

- They prove the rule. With the old code the keypad Enter leaves the map open, and Enter on Respawn opens the map, so the row fails.
- They give the shipped buttons back only at the end of a good row, see section 5.
- Each run has its own profile folder, so the user's own controls are never touched.

**`08-SCENARIOS.md`** is right except for one sentence, see section 5.

**`catalog.json`.** The change is needed, because the actions describe the row, and harmless. 56 of 56 catalog tests pass. The ID, order, groups and floors did not change.

**The comment in `PortalPlaceReader`** is right: the two waves of "a" and "a.a.a" get the same ID, and each one needs the portal that the other one lost.

#### 5. Questions and suggestions (no findings)

1. `08-SCENARIOS.md` says that "Enter and the keypad Enter press the button with the focus on the map, the card and the defeat screen". The row shows less: on the map the keypad Enter presses the button and Enter closes the map as its key; on the card and the defeat screen only Enter is pressed. A better sentence: "The keypad Enter presses the button of the map, and Enter presses the button of the card and of the defeat screen, although two actions have these keys (U-104)."
2. When the defeat row fails half way, `resetRow` does not give the shipped buttons back.
   - With the repaired game the next two rows still work with these extra keys.
   - When `setKeys` itself fails, the controls page can stay open over the start menu. `surfaceOf` then says "menu", and the next row presses Enter into that page, so it fails too.
   - The group is already red then, so this only costs time and hides the real cause. A `try` / `finally` in `defeat`, or one Escape in `resetRow`, would help.
3. The recorded run of the new steps has only this row. The two rows after it (victory, exploration) have not run after it in one process since the change, as far as the records show. The next complete run of the group will show it.

#### 6. Checks

| Check | Result |
| --- | --- |
| Built tests: `MenuKeyTests`, `MapControlTests`, `ControlBindingsTests`, `WorldInputPolicyTests`, `CampaignHudTests` | 74 passed, 0 failed |
| `node --test catalog.test.cjs` | 56 passed, 0 failed |
| Own C# program with the real `FoundationInput` and `Controls` files and the old `FoundationInput` | Results in sections 3 and 4. It is a model of `FoundationRoot` and `HandleKey`, not the game |
| Own Node script over recorded frames | Solo deaths begin with `CanRespawn false` and no teammates in all four runs shown |

**Not looked at:** the game in a window, the real focus order of Godot, pictures, and the LAN rows. I did not break the rules myself to see the tests fail; that they would fail follows from reading them.

The sources of my program are in `.local/temp/review-round-5/L01-try/`; its `bin` and `obj` are deleted.
