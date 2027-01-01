# Phase 09 - UI Review

**Audited:** 2027-01-01
**Judge:** An agent judged this. No person looked at the pictures for this review.
**Baseline:** `09-UI-SPEC.md`. Known looks were taken from `09-22-SUMMARY.md`, `09-RENDERED-EVIDENCE.md` and "Pictures" in `09-REVIEW.md`.
**Screenshots:** Real pictures of the game, code of commit `f805504b`. Runs `69f212b5-54b4-48a7-9652-66e758795c3a` and `e4c2ac60-4add-44fe-93b7-f9896f4c576a` below `.local/runs/game-tests/`. No new picture was taken.
**Interaction captures:** The pictures come from driven tests, so they show opened, focused and refused states. No motion was seen. The auditor started no game, test or build.
**Scope:** Main menu, run settings, Load, LAN, joining, in-run menu, notices, name labels, defeat, warnings, list of targets and text catalog.
**Disposition:** No blocker. 3 warnings, 8 notes. Nothing was changed in the repository by this audit.
**After the review:** W1, W2, W3, N1, N3 and N5 are repaired on the same day, see [Repairs after this review](#repairs-after-this-review). N2, N4, N6, N7 and N8 wait for the creator (U-199). The scores and findings below describe the state before the repairs.

---

## Pillar Scores

| Pillar | Score | Key finding |
| --- | --- | --- |
| 1. Copywriting | 3/4 | The texts are clear and name the reason. A failed save can stand beside an older "Saved" |
| 2. Visuals | 3/4 | Focus, main button and selected row are easy to tell apart. The entry notice hides parts of an open camp window |
| 3. Color | 3/4 | Rows that cannot be used are in the error colour. The sentence with the reason is not |
| 4. Typography | 2/4 | The start screens show one weight. The contract asks for two |
| 5. Spacing | 3/4 | Long names stay whole and no button is cut. The entry notice has no place of its own over a full screen |
| 6. Experience Design | 3/4 | Empty, locked, waiting, failed and lost states are all there. Old save results stay beside new ones |

**Overall: 17/24**

The scores are not averaged up. Typography has 2 because a rule that holds for each start screen is missing, not because a text is hard to read.

---

## Recommended fixes, by weight

| # | Finding | Kind | Origin | Smallest repair |
| --- | --- | --- | --- | --- |
| W1 | Headings and body text have the same weight on the start screens | Warning | `StartLook.Text` sets size and colour only | Use a bold font for 32 px titles and 24 px headings, and a regular font for the rest |
| W2 | Reasons of an error stand in the normal text colour | Warning | `LoadScreen.cs:41` and the feedback lines pass no colour | Give these lines `WarningTint` while they show a reason |
| W3 | "Not saved" and an older "Saved" stand in the stack at the same time | Warning | `NoticeLedger.Add` removes an older failure, but never an older "Saved" | Remove older save results when a new result comes |
| N1 | The entry notice covers values and item tiles of an open camp window | Note | The contract gives it one fixed place | Give it a place in the lower band, or show it after the window closes |
| N2 | The hint of a guest never says why rest is unsafe | Note | `HudCopy.World` leaves the line out for a guest | Derive the sentence from the state the guest already shows |
| N3 | "Back" on the run settings screen is 24 px and narrower than 200 px | Note | `SetupScreen.cs:322` | Use 20 px for this button |
| N4 | The list of sessions can show an address that the host menu does not show | Note | The host menu shows at most two addresses | Put the address of the discovery answer first |
| N5 | The entry notice is half hidden behind the page after a failed exit | Note | Both use the middle of the view | Drop the entry notice when the page opens |
| N6 | Text of the page behind shines through the menu card | Note, known | Card background is not fully opaque | Make the card opaque over the start screens |
| N7 | With long texts, the reason of a wrong value starts below the fold | Note, long texts only | The side panel scrolls | Put "Reason" first in the panel |
| N8 | With long texts, "CAMP ST" is cut without dots | Note, long texts only | The tab with the arrow clips | Let it end with dots like the tabs beside it |

---

## Top 3 Priority Fixes

1. **W3, two save results at once.** A player who reads the lower line believes that the run is saved. A new result must replace the old one.
2. **W2, reasons without the error colour.** The player sees dark load buttons and must find out which line explains them.
3. **W1, one weight.** The screens look even and flat. Two font settings in one helper repair most of it.

---

## Detailed Findings

File names below leave out the folder. The folders are in "Files Audited".

### Pillar 1: Copywriting (3/4)

- **PASS.** A refused save names the cause: "This save is from release 1.0.0. This game cannot load it." and "This save is damaged: The file is incomplete." (`draw-screens-load-foreign-15`, `draw-screens-load-damaged-16`).
- **PASS.** Dangerous steps say what is lost. The delete question names the save and the run, and "Keep" has the focus.
- **PASS.** The three entry notices for the same survivor, a new one and a dead one have the texts of the contract (`draw-return-back-7`, `draw-return-control-dead-9`, `draw-return-respawn-11`).
- **PASS.** No internal ID and no text key was seen.
- **W3, warning.** `draw-screens-save-failed-12`. The player sees "Not saved: The file could not be written." and below it "Saved". See Pillar 6.
- **N2, note.** `draw-campaign-lan-map-3` of the guest. The state says "Unsafe", and the hint says only "Wall 2 (right) in reach (E)." The host also gets "Rest is unsafe outside camp." or "Safe to rest." The same gap is in each picture of a guest. The attempt to disprove it: the code does this on purpose, because only the host knows where the guest stands. So it is a gap and no slip. The guest already shows "Unsafe" or "Resting", so a short sentence is possible.

### Pillar 2: Visuals (3/4)

- **PASS.** The filled button, the ring of the focus and the bar of the selected row look different on each start screen.
- **PASS.** The list of targets leaves the own survivor and the label visible (`draw-play-on-targets-26`, `draw-surfaces-targets-17` in both sizes). The chosen row has a clear orange ring.
- **PASS.** The red edge of damage stays visible over the menu and its pages (`draw-play-on-sound-23`, `draw-play-on-controls-24`, `draw-play-on-save-25`).
- **PASS.** The clock of the dusk warning has the sign "!" and the error colour, also over the inventory.
- **N1, note.** `draw-danger-cue-32`, `draw-conflict-original-guest-1-2`, `draw-campaign-lan-camp-13`. With the camp window open, "You now control Survivor 5." cuts the lower part of "Unemployed" and "Your money 488". On the tab Stash it hides the slots of the shirt and parts of the money and bow tiles. It goes after 4 s. The attempt to disprove it: the contract gives it exactly this place, so no rule is broken. The gap is in the contract, which moves the other notices to the lower band but not this one. The same effect on the map is known. In the camp window it is not in the known points that were read.
- **N5, note.** `draw-screens-exit-failed-18`. The dimmed entry notice shows behind the upper edge of the card.
- **N6, note, known.** Weak text of the page behind is visible in the cards Settings, Sound, Picture and Controls (`draw-surfaces-controls-1-5`). It is no worse than `09-REVIEW.md` says.

### Pillar 3: Color (3/4)

- **PASS.** Ground, panels and accent keep the colours of the contract to the eye. Yellow is used for the main button, the ring, the selection and "Changed". No pixel was measured.
- **PASS.** "Incompatible", "Damaged" and "Check this value" are in the error colour. So are the blocked rally action and the dusk warning.
- **W2, warning.** The sentence with the reason is in normal cream:
  - `draw-screens-load-foreign-15` and `draw-screens-load-damaged-16`: the line below the list of saves.
  - `draw-join-refused-1` of the guest: the line that says why the join failed.
  - `draw-loss-menu-14` of the guest: the line in the main menu after the host was lost.
  - `draw-screens-exit-failed-18`: title and reason of the page.

  Rule: "Error `#FFB39E`: Text of errors and of rows that cannot be used". The attempt to disprove it: the line on the Load screen stands below a row in the error colour, so the state is not hidden. But the rule names the text of errors, and the failed save inside the menu does use the colour. So the same kind of message has two looks.

### Pillar 4: Typography (2/4)

- **PASS.** In the run and the menu look, titles are bolder than the text (`draw-campaign-defeat-73`, `draw-surfaces-run-menu-30`).
- **PASS.** Sizes follow the four steps of the contract to the eye. Small names are on item tiles only.
- **W1, warning.** `draw-screens-setup-clean-10`, `draw-screens-setup-wrong-9`, `draw-screens-load-14`, `draw-join-list-2`. Screen titles, pane headings, labels and quiet facts all have the same medium weight. Only the title "KingdomZombies" is bolder. Rule: 400 for body and controls, 700 for headings and screen titles. The attempt to disprove it: `StartLook.Text` sets size and colour, and `FoundationRoot.cs:38` makes the only bold font of these screens, for the main title. So code and pictures agree. Size still gives an order, so no player is stopped.
- **N3, note.** `draw-screens-setup-clean-10`. "Back" is 144 px wide with 24 px text. Rule: buttons narrower than 200 px have 20 px. The same button on the Load screen has 20 px.

### Pillar 5: Spacing (3/4)

- **PASS.** A name of 40 Chinese letters is whole in the list of runs, the list of sessions, the joining page and the settings.
- **PASS.** With long texts, all buttons of the Load screen, the settings, the menu, the exit page and the defeat screen grow and stay whole in both sizes (`draw-surfaces-load-38`, `draw-surfaces-setup-solo-14`, `draw-surfaces-exit-failed-34`, `draw-surfaces-defeat-37`).
- **PASS.** The large set shows the same layout as the small set, with sharper text. It has no finding of its own.
- **PASS.** "Guest 2 lost connection" stands in the lower band with the inventory open and covers nothing.
- **N1, note.** See Pillar 2. The entry notice is the only phase 9 notice without a free place over a full screen.
- **N7, note, long texts only.** `draw-surfaces-setup-wrong-15`. "Reason" is the last visible line, and its text needs a scroll. The edited row is cut by the lower edge of the list. The contract lets both areas scroll. With the delivered texts the reason is visible (`draw-screens-setup-wrong-9`).
- **N8, note, long texts only.** `draw-surfaces-stash-20`. "CAMP ST" ends without dots before its arrow. The other cut tabs have dots, which U-168 accepts.

### Pillar 6: Experience Design (3/4)

- **PASS.** Empty: "No saved runs" with the focus on Back. The LAN screen says what to do next.
- **PASS.** Locked: an empty night length turns Start off and names file, field, value and reason.
- **PASS.** Waiting: "Saving...", the joining page with its limit of 30 seconds, and the spectator card.
- **PASS.** Failed exit: retry, return to play or leave without saving, with the last good save on the page.
- **PASS.** Loss: both other screens tell about the lost player, and the guest gets a reason in the main menu.
- **PASS.** Defeat: the host has New run, Load save and Main menu. The guest has Main menu only and is told why.
- **W3, warning.** `draw-screens-save-failed-12` shows a failure above an older "Saved". `draw-screens-saving-13` shows two times "Saved". `draw-surfaces-exit-failed-34` shows "Saved" beside "The run was not saved" in both sizes. Rule: "Saved" shows for 3 s "in the place of" "Saving...". The contract has one line for the state of saving, not a history. The attempt to disprove it: it needs a second save within 3 s and then ends by itself, and no rule forbids it in so many words. But it can happen with an autosave just before a manual save or an exit, and then the two messages say the opposite.
- **N4, note.** `draw-join-host-menu-3` and `draw-join-list-2`. The host menu lists two addresses. The guest sees another one for the same host. A player who reads the address aloud cannot match them. It depends on the network cards of the PC. The name of the run still identifies the session.

---

## Known points, judged again

None is worse than it was described.

| Point | Picture |
| --- | --- |
| The menu of a host with a 40-letter name scrolls and hides "Quit game" | `draw-join-host-menu-3` |
| The entry notice covers two entries of the map legend with long texts | `draw-surfaces-map-28`. In the large `draw-surfaces-map-note-29` it is gone and the legend is whole |
| The victory card covers the first line of the own label with long texts | `draw-surfaces-victory-35` |
| The alarm message covers the edge of the stamina bar and "Move speed" | `draw-night-alarm-39`. The stamina number stays readable |
| The refused recall covers the same place | `draw-campaign-lan-rally-notice-11` |
| Names on stash tiles overlap with long texts (U-180) | `draw-surfaces-stash-20` |
| Texts of HUD, inventory, camp and site panel end with dots (U-128, U-148, U-168) | Both sets of `surfaces` |
| The list of profiles is wider than the rest (U-126) | `draw-surfaces-menu-1` |

The page "Picture" is not in the table of menu pages in the contract. U-106 explains it, so it is no finding.

---

## UI-SPEC Violations

- Two weights: broken on the start screens (W1).
- Error colour for the text of errors: broken for reasons outside rows and panels (W2).
- "Saved" in the place of "Saving...": kept for one save, not across two saves (W3).
- Button narrower than 200 px at 20 px: broken for one button (N3).

Registry audit: not relevant. This is a Godot game without a component registry.

---

## Not checked

- Motion, sound, timing and the feel of the keys. Only still pictures were seen.
- Exact colours and contrast. They were judged by eye.
- The large size with the delivered texts. The large set has long test texts only.
- Linux.
- The list of targets in other groups. Only `play-on`, `surfaces` and `surfaces-large` have a picture of it. No picture of campaign solo, rally, campaign LAN, camp solo, camp LAN, survivors solo, survivors LAN or campaign expanded shows it.
- The frames of the portal explosion (`portal-clip`) in campaign solo.
- All pictures of the hub run `65a68009-7cc2-4022-918f-e16eb0d66c1b`.
- Four players on one screen. No picture that was seen shows four.
- Entry notice "Another player has your old survivor" and the waiting state without a free survivor. No picture in these groups.

---

## Files Audited

Viewed at full size, each picture:

| Row | Folder in run `69f212b5` | Pictures |
| --- | --- | --- |
| `persistence.solo.screens` with play-on | `d9ac1784` | 27 |
| `persistence.solo.surfaces` | `28578204` | 42 |
| `persistence.solo.surfaces-large` | `ec4683ae` | 42 |
| `persistence.lan.join`, `return`, `loss` | `459fadfd`, host and guest | 20 |

Viewed at full size, single pictures: `draw-danger-cue-32` and `draw-night-alarm-39` (`3c687b7c`), `draw-conflict-original-guest-1-2` (`02e4eb6d`), `draw-campaign-lan-map-3` and `draw-campaign-lan-camp-13` of the guest (`030d4b2d`), `draw-campaign-defeat-73` (`1be12fc6`).

Viewed only as small copies on sheets, good for layout and not for fine detail:

| Row | Folder | Pictures |
| --- | --- | --- |
| Campaign solo, without the portal clip | `1be12fc6` | 37 |
| Camp solo | `3c687b7c` | 39 |
| Camp LAN | `5c468739` | 16 |
| Campaign LAN | `030d4b2d` | 28 |
| Survivors solo | `367aa57d` | 30 |
| Survivors LAN | `02e4eb6d` | 15 |
| Campaign expanded | `c85a86b7` | 7 |
| `campaign.solo.rally`, run `e4c2ac60` | `f693f8c9` | 13 |

Code read in part to find causes, below `src/godot-game/game/foundation/`: `style/StartLook.cs`, `FoundationRoot.cs`, `setup/SetupScreen.cs`, `setup/LoadScreen.cs`, `setup/SetupRowPane.cs`, `notices/NoticeLedger.cs`, `hud/HudCopy.cs`, `hud/FoundationSpectatorPanel.cs`, `menu/RunMenuPanel.cs`.

## Repairs after this review

Written by the agent that made the repairs. Agents looked at the new pictures afterwards, see "Repairs after the two checks" and "Repairs after the new pictures" in [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md). The scores were not given again.

Each finding was checked against the code first, and all of them are right.

| # | What is different now | Commit | Decision |
| --- | --- | --- | --- |
| W1 | Titles and headings of the start screens are bold. All other texts, fields and buttons are lighter than before. Both weights come from the one font of the engine, so each language has them. No delivered text and no name of 40 letters is cut by it | `1486e377` | U-191 |
| W2 | Each sentence that tells a failure has the error colour: a foreign or damaged save, a refused or lost join, a lost host, a failed exit, and a profile or setting that was not kept. What somebody chose keeps the usual colour. Two sentences were missed at first and have it now: the failed search for LAN sessions, and the reason below "The run cannot start" | `1486e377`, `8aca2186`, `2c13ef07` | U-192, U-200, U-201 |
| W3 | A new failure takes each older "Saving…", "Saved" and "Autosaved" away at once. The same good result stands once. While an exit save runs or has failed, no older good result stands (U-203) | `e5597842` | U-193 |
| N1 | Over the inventory and the camp window the entry notice is one line at the left end of the lower band | `44854b55` | U-194 |
| N3 | "Back" of the run settings has 20 px. So has "Dismiss" of the recovery line, which broke the same rule | `1486e377` | U-191 |
| N5 | The page of an exit save takes the entry notice away. A new one waits for the play | `44854b55` | U-194 |
| N2, N4, N6, N7, N8 | Nothing | none | U-199 |

The contract has the new rules in "Typography", "Color", "Bands", "Notice stack" and "Joining".

**After the new pictures.** An agent opened all 131 pictures of the persistence rows after these repairs. W1 to W3, N3 and N5 look right there. N1 is right in three pictures of the other rows, see "Views that the persistence rows do not show" in the evidence. It found five more things, and four broke the contract. They are repaired in `ac5a8940`, `b8a1d9ec` and `0af2d4f3` (U-205 to U-208): the text size of "Back", "Refresh", Cancel, Keep and "Delete save", the text colour of a warning in the run, and the place of the label "Local profile". A check in the game now asks every button and every kind of notice for its size and colour. The pictures of these last repairs were taken in run `ad73ebe0` and are right.
