# Phase 08 — UI Review

**Audited:** 2026-12-26
**Baseline:** Approved native Godot design contract, `08-UI-SPEC.md` (front matter `status: approved`), with decisions U-106 to U-113 in `08-DECISIONS.md`.
**Screenshots:** Pictures kept from four window runs: `35c7fc35` (map), `e1982c2e` (solo) and `b9875db0` (LAN) on commit `37e2a3a5`, and `abb136b2` (camp) on `2bd6bd17`. 50 of them were opened at full size. Contrast was measured from their pixels. No game, build or test was started for this review.
**Interaction captures:** off. They do not apply to a native Godot game. Findings about interaction come from pictures taken after an action, or from the code, and say so.
**Scope:** Windows, 1280×720, solo and a host with one guest. No claim for Linux, four players, other window shapes or motion.
**Disposition:** No finding must be repaired before the merge. Two findings of this phase are faults against the contract (UI-01, UI-03). Both are small, and play goes on without the repair.
**After the review:** UI-01, UI-03 and UI-04 are repaired on the same day; see [Repairs after this review](#repairs-after-this-review). The scores and findings below describe the state before the repair.

---

## Repairs after this review

Review round 19 read the repairs and is clean on `e50653d3`. The pictures come from the short run on `fd93aa4e`: `e4c049dc` (map and portal, solo) and `3999b719` (night, host and guest).

| # | Repair | Commit | Test | Seen |
| --- | --- | --- | --- | --- |
| UI-01 | A light line, one authored pixel thick, around the pictures of camp, portal and ruin on both maps and in the legend (U-114). It reaches 3.97 on explored ground and 6.54 on the dark body of the picture | `03b7ba9f` | `Outline_PackedPicture_ClosesEveryEdge`, `MapPictures_OnTheTerrain_HaveTheContrastOfAGraphic`, and the judge of the window pictures | Camp and portals are clear on strip, map and legend. On the strip only a part of a ruin could be seen, because the token of the player covers it |
| UI-03 | The "!" has the colour of its text | `80273ff7` | `ClockWarning_Sign_HasTheColourOfItsText` | Yes, on host and guest |
| UI-04 | Only the box gets dark; the words "Ready arrows" keep the colour of a disabled text, contrast 3.50 to 4.14 | `52df7108` | `ReadyArrows_WithoutABow_StayReadable` | Yes |

The other findings stay open. The texts for issues about the empty wall sites (UI-06) and the tooltips (UI-08) are written. No new score was given.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 3/4 | The new texts match the contract. The transfer notice above the victory card still shows an internal ID (#53). |
| 2. Visuals | 3/4 | Clear focal points on every new surface. Living portals and building sites float above the ground line. |
| 3. Color | 2/4 | The markers for camp, portal and ruin do not reach the contrast of 3.0 that the contract asks for on explored ground. |
| 4. Typography | 4/4 | The new surfaces use only the four sizes and two weights of the contract. |
| 5. Spacing | 3/4 | All bands stand where the contract puts them. The notice slot covers a part of the stamina bar and the speed text. |
| 6. Experience Design | 3/4 | Blocked, pending, refused and late states are all there. The victory card hides a guest's pockets until the host continues. |

**Overall: 18/24**

---

## Recommended fixes, by weight

**Must be repaired before the merge: none.** No finding stops a player, hides a required result or gives away hidden places.

"Fault" means that it contradicts the contract or the specification, or cannot be read. "Taste" means that it works and could be better.

| # | Finding | Kind | Origin | Repair |
|---|---------|------|--------|--------|
| UI-01 | Camp, portal and ruin markers are weak on explored ground, the ruin most of all | Fault | This phase | Small |
| UI-02 | The victory card covers a guest's pockets, and the guest cannot close it | Taste; the contract accepts it | This phase (D-12) | Medium, needs a decision |
| UI-03 | The "!" of the night warning is cream, not the warning colour | Fault, small | Older (07 UI-08), but this contract names the colour | Very small |
| UI-04 | "Ready arrows" cannot be read while no bow is held | Fault | Older | Very small |
| UI-05 | "Control transferred · survivor-07" shows an internal ID | Fault | Older, #53 | Small |
| UI-06 | Living portals and building sites float above the ground line | Fault of the picture | Portals: known in U-107 and U-113. Sites: older | Very small for portals; sites not measured in the code |
| UI-07 | Main menu is the orange button on a guest's victory card | Taste; the contract allows it | This phase | Very small |
| UI-08 | Tooltips repeat the text of their button and cover things | Taste | Older, partly #53; new on the defeat screen | Small |
| UI-09 | The name label of the own player is always yellow, which is the map colour of player 1 | Taste | Older label, new conflict with the map | Small |
| UI-10 | The notice slot covers a part of the stamina bar and the speed text | Taste; the contract places it there | Older slot, new messages | Small |
| UI-11 | A bag window shines faintly through the victory card | Taste | This phase | Very small |
| UI-12 | The controls page has no headings for its two columns | Taste | Older (#49) | Small |

### Top 3

1. **UI-01: map markers.** A player who looks at the strip for a destroyed portal sees a few dark pixels. Draw the three pictures on a dark plate, as `MapPainter.Token` does for players, or give them a 1 px cream outline. Place: the default case of `MapPainter.Mark`. Both maps use it, so one change repairs both. Check the picture tests that look for map markers (U-58).
2. **UI-02: victory card for a guest.** Until the host continues, a guest cannot see most of the carried cells in the inventory or the camp window. Let the card shrink to its title line while a full screen is open. This changes D-12 and the contract, so it needs a decision first.
3. **UI-03: warning sign of the clock.** Give `_clockWarning` the same colour as `_clock` in `HudPaneVitals.UpdateClock`, which has the needed call one line below. Then the pair reads as one warning.

---

## Detailed Findings

### Pillar 1: Copywriting (3/4)

- PASS: the texts of clock, map, rally, victory and defeat in `en.json` match the contract. The form for one archer shows ("2 melee · 1 archer", `night-blocked-1`). A refused send says "No money was spent.", and a refused recall does not mention money (`rally-refused-9`, `rally-notice-11`).
- PASS: texts that name E, I or M follow the buttons that the player chose (`ControlNames.InText`, read in the code).
- UI-05: in `lan-transfer-15` the notice stands directly above the victory card, so the ID is easy to see. The People tab says "Survivor 7". Filed as #53, point 2.
- Note: "Stage 0" follows the contract (UA-6), but nothing in the game explains the word. The text catalog of Phase 9 is a good place to look at it.

### Pillar 2: Visuals (3/4)

- PASS: map, prompt, card and defeat screen show first what the contract wants seen first. Damaged portals, the clip and the ruin are clearly different. The ruin stands on the ground line.
- PASS: spit and burst keep their green at night (`night-spit-4`, `night-burst-6`). The zombies in front of the wall can be seen at the darkest hour.
- UI-06: about 10 px of hill show between an intact portal and the ground line (`portal-intact-8`). The stones hide the gap once the portal is damaged. U-107 and U-113 leave this to pull request #44: `PortalStage.Rocks` goes from -70 to -68. The empty wall site has a gap of about the same kind (rocks end near y 525, the ground is at y 537: `map-sun-60-4`, `victory-site-70`). No open issue names it. Look at it when #44 is in, and file it if it stays.
- Note: a portal's beam at the left portal goes toward the camp and fills most of the view for a moment (`rally-portal-beam-61`). HUD texts stay readable. U-56 chose the direction. This is no fault.

### Pillar 3: Color (2/4)

- UI-01: the contract says that markers on the terrain are graphics and need 3.0. It calculated this only for the cream markers. Measured against explored ground `#59714C`:

  | Part | Colour | Contrast |
  | --- | --- | --- |
  | Cream walls, towers, borders | `#E6DCC8` | 3.97 |
  | Edge of explored ground | `#151C20` | 3.19 |
  | Brightest large part of camp and portal | `#D0B977` | 2.80 |
  | Body of camp, portal and ruin | `#50493D` | 1.65 |
  | Middle tone of the three pictures | `#93845B` | 1.46 |

  Camp and portal can still be found by their bright core. The ruin has only about 10 bright pixels on the strip and reads as a smudge (`expanded-card-5`, x 830). The expanded map is twice as large and has the portal's name, but the name does not say that the portal is destroyed.
- UI-03: in `night-warning-2` and `window-night-warning-6` the "!" is cream and the text beside it is `#FFB39E`. The words carry the warning, so nothing is lost.
- UI-04: the whole tile is darkened (`HudPaneActions.UpdateAmmo`, `Colors.DimGray`). The text reaches a contrast of at most 1.79. "Left hand" beside it has about 5.8. Use the disabled text colour of the palette and leave the tile as it is.
- UI-09: a guest is a blue triangle with a 2 on both maps, but the label over his head is yellow (`rally-refused-9`). Yellow belongs to player 1 there. The number and "You" keep it clear.
- PASS: the orange accent appears at the focus ring, at the edge of a usable rally action and at the first button of card and defeat screen, as listed. The defeat button shows a cream ring, because an orange ring on an orange button would not be seen.

### Pillar 4: Typography (4/4)

- PASS: the campaign code sets a font size in one place only, for the 32 px defeat title. The digits on the tokens are 16 px. Everything else comes from the theme.
- PASS: with the expanded test texts, all text of prompt, card and defeat screen wraps and stays whole. The map scrolls (`expanded-*`).
- Note, older: "Paid work" and "Orders" on the site panel still have different sizes and weights (07 UI-03). The inventory uses small captions of about 11 px. Both are outside this phase.

### Pillar 5: Spacing (3/4)

- PASS: seen at their places: prompt (320, 544), prompt with a message (320, 520), card (424, 160), card for a spectator (512, 160), map (24, 112) and strip (24, 700). The strip is hidden under a full screen. The card moves below the transfer notice.
- UI-10: "Squad not recalled: You are out of reach." covers the lower edge of the stamina bar and the word "Move" for two seconds. Its own text is whole.
- Note: the message of the prompt starts 8 px right of the lines above it. It lines up with the action below it, so this is no fault.
- Note: the lower quarter of the map is empty with one or two players. Four lanes need the room.

### Pillar 6: Experience Design (3/4)

- PASS: seen: no target, too little money, ready, out, the wait after a changed offer, recall, returning, a refusal in the prompt and one in the notice slot. Each blocked action gives its reason in words.
- PASS: Main menu on the card asks first, and the focus starts on "Keep playing" (`victory-leave-75`). A spectator keeps clock, strip, map and card. The focus starts at "Next teammate" (U-106).
- PASS, from the code: the buttons of the card take no focus, and the buttons of the defeat screen open after 500 ms.
- UI-02: in `lan-camp-13` the card lies over most of the carried storage and a part of the stash. Tabs and Close stay free. The contract knows this and accepts it.
- UI-07: a guest's only button is Main menu, in the colour and place that Continue has for the host (`lan-victory-12`). A guest who wants to clear the view may press it. The leave question catches the mistake. Use the normal button style when Continue is missing.
- UI-08: on the defeat screen a tooltip "New run" lies over the button "New run" (`defeat-79`). Give a button a tooltip only when it says something new (`FoundationCampLayout.ButtonAt`).
- UI-11: letters of the bag window can be seen faintly through the card (`victory-bag-67`). The map got an opaque backing for the same reason.
- UI-12: the page works with keys and mouse, and the map key is on it (`victory-controls-3-74`). Nothing says that the second column is a second button for the same action.

---

## UI-SPEC Violations

Both are repaired, see above.

- **UI-01:** contrast of the camp, portal and ruin markers below 3.0.
- **UI-03:** colour of the "!" in the last 30 seconds of daylight.

UI-04, UI-05 and the building sites of UI-06 are older faults outside the contract of this phase. Issues #39 and #50 are about rules of the game and not about its surface. #52 (fleeing animals share one place) can be seen in several pictures and stays filed.

Registry audit: not applicable. There is no `components.json`, and the contract lists no registry.

---

## Not checked

- Four players on the strip and in the roster (Phase 11), Linux, and windows that are not 16:9.
- Motion, flicker and sound. A picture cannot show them.
- Defeat because no survivor is left, both causes together, the map while it loads and the map with its error text. The pictures opened here do not show these states.

---

## Files Audited

- `08-UI-SPEC.md`, `08-DECISIONS.md` (U-106 to U-113), `07-UI-REVIEW.md`, the notes of the window runs, issues #39, #50, #52 and #53
- `src/godot-game/game/foundation/campaign/surfaces/`: `MapPainter.cs` read in part; the others searched for colours, sizes, focus and tooltips
- `src/godot-game/game/foundation/hud/`: `HudPaneVitals.cs`, `HudPaneActions.cs`, `HudRunScene.cs` in part
- `src/godot-game/game/foundation/session/FoundationView.cs`, `camp/FoundationCampLayout.cs`, `controls/ControlNames.cs`, `style/StylePalette.cs`
- `src/godot-game/game/content/text/en.json`: rows of clock, campaign and outcomes
- Pictures: 3 of the map run, 32 of the solo run, 12 of the LAN run and 3 of the camp run
