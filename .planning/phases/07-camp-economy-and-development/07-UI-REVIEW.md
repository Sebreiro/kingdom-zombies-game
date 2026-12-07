# Phase 07 — UI Review

**Audited:** 2026-12-06
**Baseline:** Approved native Godot design contract, `07-UI-SPEC.md` (front matter `status: approved`), with the Phase 7 creator decisions UA-1 to UA-13 and D-29/D-38.
**Screenshots:** Retained Run 13 captures (`.local/runs/game-tests/4bdc0420-5a3a-4576-9b45-c2c2f13ff3af/`); a representative subset of the solo and LAN host draws was opened for this audit. No new captures; no game or test run was started.
**Interaction captures:** off. Not applicable to this native Godot executable (no web dev server). Interaction findings below are code-derived or read from retained post-interaction draws.
**Scope:** Windows 1280×720 reference canvas, solo and rendered LAN host. No Linux, four-player, or release claim.
**Disposition:** ADVISORY. The creator accepted every Run 13 image (J1–J5, "All good", 2026-12-06). Every finding below is a **polish item for a later phase**. One finding (UI-01) departs from the letter of the UI-SPEC and is flagged as such, but it is not treated as blocking.

---

## Pillar Scores

| Pillar | Score | Key Finding |
|--------|-------|-------------|
| 1. Copywriting | 3/4 | Contract copy is used almost verbatim; the tier-3 upgrade block shows its reason as the button label instead of a priced action plus reason. |
| 2. Visuals | 3/4 | Focal points match the contract; disabled priced buttons are hard to tell from enabled ones, and the People detail has a large empty band. |
| 3. Color | 3/4 | 60/30/10 and the accent list are respected; colors are hard-coded `new Color(...)` literals rather than theme or palette lookups. |
| 4. Typography | 3/4 | Three sizes, two weights as declared; the site panel's **Orders** heading renders in a different face from the camp window's headings. |
| 5. Spacing | 3/4 | Measured positions match the contract frames; the site panel body packs its sections tightly and the Main building Orders column leaves an empty block slot. |
| 6. Experience Design | 3/4 | Empty, pending, blocked and overflow states are all present; the disabled state relies on a subtle fill change and the reason line alone. |

**Overall: 18/24**

---

## Top 3 Priority Fixes (polish, later phase)

1. **UI-01 — Tier-3 upgrade block shows the reason as the button label** (UI-SPEC departure, Copywriting / Main building tab and site panel). `draw-main-repair-22.png` shows a disabled full-width button reading **Highest tier reached.** with no explanation line, followed by an empty 112 px slot. The contract says "Only actions that are possible for the site's current state appear" and lists **Highest tier reached.** as a *reason* placed next to a disabled button. Fix: in `FoundationCampSites.cs` (around line 115, the `HighestTier` null-price row) either drop the upgrade block at tier 3 so **Repair** becomes the first block at y 44, or render it as a disabled **Upgrade** button with **Highest tier reached.** in its note label (`FoundationCampWindow.Main.cs:153–158`).
2. **UI-02 — Disabled priced buttons look enabled.** `draw-window-night-warning-6.png` (carried money 0) and `purchase-overflow-2.png` (fireside 9 / 8) both show **Buy recruit · 12 money** with the same wood frame and cream label as the enabled state; only the reason line signals the block. The contract keeps cream text on disabled wood, so add a second non-color cue within that rule: for example the `status.locked` glyph before the label, or a stronger `#2F3331` disabled fill with a dimmed frame in `InspectionTheme.tres`.
3. **UI-03 — Site panel headings use a different face.** In `draw-sites-panel-14.png` and `draw-repairs-progress-17.png`, **Orders** renders in a wider, heavier face than **Paid work**, the site title and the camp window's **Orders**. `FoundationSitePanel.cs:277–293` builds it via `Line(size: 24)` plus `_layout.Heading`, while the camp window uses `TextAt(heading: true)`. Fix: build site-panel headings through the same helper as `FoundationCampWindow.Main.cs:44`, so they use Liberation Sans Bold through the theme's `Bold` variation (UI-SPEC Typography).

Further polish items: UI-04 to UI-09 below.

---

## Detailed Findings

### Pillar 1: Copywriting (3/4)

- PASS: Tab labels, **Close camp**, **Close site**, **Buy recruit · {price} money**, **{Role} · Current job**, **Sell {q} × {food} · {p} money**, header counts, recruit note, the three job requirements, empty-state heading and body (**No survivor selected.**, **Select a survivor to see their job, activity and job prices.**), the money and fireside blocked reasons, the paid-order lines, **Workers {n} / {max}**, **Order placed. Unassigned workers start when it is safe.**, the repair explanation and **Day {n} · Night in {m:ss}** all match the contract verbatim in the solo and host draws.
- UI-01 (see Top 3): **Highest tier reached.** is used as a button label.
- UI-04 (minor): `draw-repairs-progress-17.png` shows **Upgrade to tier 2 · 60 money** with **A paid order is already in progress here.**, which is correct copy. The tooltip for every order button concatenates label and note (`FoundationCampWindow.Main.cs:156`), which duplicates the visible note. Consider using the note alone as the tooltip.

### Pillar 2: Visuals (3/4)

- PASS: The focal points match the contract. They are **Buy recruit** plus counts (People), the Sell button under Proceeds (Food sales), the paid-work block (site panel, `repairs-progress-17`), the accent selected tab and row insets, and the right-docked site panel leaving 784 px of world visible.
- UI-02 (see Top 3): disabled and enabled priced buttons are visually alike.
- UI-05: The People detail leaves a ~70 px empty band between the activity line (y ≈ 289) and the first job button (y ≈ 362) when the reason/feedback line is empty (`draw-people-roles-10.png`). That is the reserved two-line reason slot (detail-local 92–140), so it matches the contract, but it reads as a gap. Consider collapsing the slot when it is empty.
- UI-06: The roster scrollbar grabber (`draw-purchase-overflow-2.png`, x 488–520) is a pale, borderless block that is brighter than the roster rows and competes with them. Style the `VScrollBar` grabber with the `#44554F` hover fill and a wood border, not the default light fill.

### Pillar 3: Color (3/4)

- PASS: Panels use the `#18252B` backing; rows and tracks use `#35433F`. The accent appears only on the focus outline (Food sales and Main building tabs, Build Tower focus), the selected tab and row insets, the site selector (`FoundationSitePanel.cs:179,202`) and the recruit highlight (`FoundationCampWindow.People.cs:263`), which are exactly the four reserved uses. The paid-repair bar uses `#C86C64` and the overflowed fireside count uses `#FFB39E`, as specified.
- UI-07: Palette values are hard-coded as float literals in six places (`FoundationSitePanel.cs:179,202,316,329`; `FoundationCampWindow.Main.cs:180,196`; `FoundationCampWindow.People.cs:183,263`), and the two bar builders duplicate each other. Move them to one palette class (or to `ui-kit.json` lookups) so a palette change cannot drift between the camp window and the site panel.

### Pillar 4: Typography (3/4)

- PASS: Font sizes in the camp code are only 16, 20 and 24 (`AddThemeFontSizeOverride` calls in `FoundationCampWindow.*.cs` and `FoundationSitePanel.cs`); roster group headings are 16 px bold; weights are 400/700.
- UI-03 (see Top 3): a mismatched heading face in the site panel.
- UI-08 (minor): The night-warning glyph `!` (`FoundationHudState.cs:16`) draws in the default cream while the clock text beside it draws in warning emphasis (`draw-window-night-warning-6.png`). Tinting the glyph too would make the pair read as one warning.

### Pillar 5: Spacing (3/4)

- PASS: The measured frames match the contract. The camp window spans y 112–640, the HUD action row is uncovered in every draw, the tab strip sits at about x 620–1100 with **Close camp** at about x 1112–1246, the People header is at screen y 160, the job rows start at detail y 144 with a 52 px pitch, and the Food quote rows and Sell button fall at the declared y offsets.
- UI-09: The site panel body stacks the status, **Paid work** and **Orders** sections with only about 4 px between them (`draw-repairs-progress-17.png`: **Workers 3 / 3** at y 366, **Orders** at y 397), where the camp window uses 8–16 px. Add an `sm`/`md` separator between the three blocks of the 416 px column (`FoundationSitePanel.cs` around lines 213–272).
- See UI-01: the empty 112 px slot under the tier-3 block in the Main building Orders column.

### Pillar 6: Experience Design (3/4)

- PASS: Retained draws cover every contracted state. These are empty (no selection, no paid work order), blocked (money, fireside overflow, order in progress), success feedback, live paid repair, overflow (roster scroll with 10 survivors), LAN host with roster, the night warning over an open window, and the HUD **Open inventory** kept visible. Focus wraps per D-38 (passed in `phase07.solo.people`). There is no destructive action, so the absence of a confirmation is correct.
- UI-02 applies here as well: a player who scans by button appearance sees **Buy recruit** as available until they read the reason line.
- Note: transient tooltips appear in two settled draws (**Survivor 8** over the roster in `draw-people-roles-10.png`, **People** under the tab in `draw-window-night-warning-6.png`). The contract excludes transient tooltips from the settled-view rule, so this is a capture-hygiene note, not a defect.

---

## UI-SPEC Violations

- **UI-01** only: the tier-3 upgrade row is shown as a disabled button whose label is the reason, against "Only actions that are possible ... appear" and the rule that reasons are written next to the button. The creator accepted this image (J3), so it is recorded as polish, not as a blocker.

No other contract violation was found. Registry audit: not applicable (no `components.json`; UI-SPEC Registry Safety lists none).

---

## Files Audited

- `.planning/phases/07-camp-economy-and-development/07-UI-SPEC.md`, `07-RENDERED-EVIDENCE.md` (Creator judgments), `07-VERIFICATION.md`
- `src/godot-game/game/foundation/FoundationCampWindow.cs`, `.People.cs`, `.Food.cs`, `.Main.cs`
- `src/godot-game/game/foundation/FoundationSitePanel.cs`, `FoundationCampSites.cs`, `FoundationHudState.cs`, `FoundationHud.Live.cs`
- Run 13 images: solo `draw-people-roles-10`, `draw-sales-quote-11`, `draw-sites-panel-14`, `draw-repairs-progress-17`, `draw-main-repair-22`, `draw-window-night-warning-6`; LAN host `draw-purchase-overflow-2`
