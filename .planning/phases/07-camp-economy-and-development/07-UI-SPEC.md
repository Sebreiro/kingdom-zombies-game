---
phase: "07"
slug: "camp-economy-and-development"
status: approved
reviewed_at: 2026-11-30
shadcn_initialized: false
preset: none
created: "2026-11-30"
revised: "2026-11-30"
---

# Phase 07 — UI Design Contract

**Amended 2026-12-22 (quick 261222-i0x):** [specification 17.6](../../../specs/0.1/initial-spec.md#176-in-game-screens-in-the-last-camp-style-2026-12-22-quick-261222-i0x) replaces these parts of this contract for the screens inside a run: the frame of the camp window and its header row (now a full screen with the tabs at the top left), the 32 px cells (now 44 px), the wood look and the color table, and the 16 px minimum text size for item tiles, equipment slot labels and quick slot numbers. It also replaces the rule that the HUD action row stays visible while the camp window is open: the window now hides the row and keeps health, stamina, load and the clock in view. The site panel keeps its place and leaves the action row uncovered. The reason **Close the camp first (I).** is not shown while the button is hidden. [Specification 17.5](../../../specs/0.1/initial-spec.md#175-living-characters-falling-arrows-sound-and-an-in-run-menu-2026-12-22-quick-261222-q4v) changes how **I** opens the own inventory: it appears only after the survivor has opened the bag, moving, attacking or closing ends that, and **Open inventory** is disabled meanwhile. All other behavior and wording below stay in force.

## Authority and delivery boundary

Use [07-SPEC.md](07-SPEC.md) R24 and AC-40/AC-41 with the transaction checks they depend on (AC-05–AC-07, AC-11–AC-15, AC-21–AC-24, AC-27–AC-36), the locked creator decisions D-01–D-18 in [07-CONTEXT.md](07-CONTEXT.md), [game specification §§3.2–3.3, 6.4, 7.1–7.3, 8 and 13](../../../specs/0.1/initial-spec.md), and the asset obligations UI-01, UI-04, UI-12, UI-16, UI-17, UI-18 and UI-26 in the [asset plan](../../../specs/0.1/assets-and-resources.md). Phase 8 owns the rally panel, minimap, retaliation warnings and defeat screen. Phase 9 owns saves and the complete settings experience. Phase 12 owns stash filtering; no filtering control is added here.

This contract extends the **delivered** Phase 6 interface. Where the approved [06-UI-SPEC.md](../06-survivors-inventory-and-combat/06-UI-SPEC.md) and the delivered code disagree, the delivered code and the 06-26 layout repairs govern: controls are laid out from their real combined minimum size, captions are created unwrapped, and a view counts as settled only when nothing is covered, escaping or unbuilt. The class names proposed in 07-RESEARCH.md and the 07 plans (`CampWindow`, `CampViewProjection` and similar) are not binding; the planner names new types.

Every displayed price, count, quantity, eligibility, activity, health and progress value comes from the latest committed authoritative state. One command path serves solo, host-local and guest play. Tab selection, the selected survivor, the selected food, the typed quantity, scroll positions and bag-window positions are view state. Open panels never pause time, work or threats.

Choices marked **Creator decision UA-n (2026-11-30)** were open after the upstream artifacts and were answered by the creator on 2026-11-30. UA-1 was rejected. Its replacement, which keeps the HUD action row visible and usable, is the layout below. Every other UA choice was accepted as written. The table at the end records each answer.

## Design System

| Property | Value |
| --- | --- |
| Tool | none |
| Preset | not applicable (native Godot 4.7.2 / C# project; no web UI stack) |
| Component library | none; delivered Godot Controls, the packaged Theme and the project's own layout helpers |
| Icon library | Packaged UI-04 status glyphs in `ui-identity.json` (`status.money`, `status.locked`, `status.warning`, `status.error`, `status.waiting`, `status.success`, `status.busy`, `status.food`, `status.role`, `status.activity`) and the canonical IT-01–IT-24 item atlas (IT-08 Berries, IT-09 Fruit, IT-10 Meat) |
| Font | Liberation Sans (Body and ControlLabel roles; bold through the theme's `Bold` FontVariation), glyph fallback `Fallback.ttf`. Perfect DOS VGA 437 stays reserved for the 32 px Display role, which Phase 7 does not use |
| Theme | [InspectionTheme.tres](../../../src/godot-game/game/assets/ui/InspectionTheme.tres), loaded through `FoundationInventoryArt.Theme` exactly as the HUD and inventory do |

A search on 2026-11-30 found no `components.json`, Tailwind or PostCSS configuration. The shadcn gate and the package component-inventory gate do not apply, so the Component Inventory section is omitted. The delivered building blocks listed under Layout are project source, read from the files on 2026-11-30 (`FoundationHud.Live.cs`, `FoundationInventoryWorkspace*.cs`, `Foundation.tscn`). The list is a reuse guide, not an allowlist.

## Spacing Scale

Declared values (multiples of 4), identical to `ui-kit.json` `spacing` and the Phase 6 contract:

| Token | Value | Usage |
| --- | --- | --- |
| xs | 4px | Gap between role rows, glyph-to-text separation, focus outline width, selection inset, header-row top inset |
| sm | 8px | Gap between related controls (the delivered `RowGap`), the right margin of **Close camp** and **Close site**, the gap between a panel's bottom edge and the HUD action row |
| md | 16px | Column gutters, panel inner margins, the 16 px bars, the clear band at the bottom of every panel |
| lg | 24px | Screen safe margins; one Body text line |
| xl | 32px | Item icon cells in food rows |
| 2xl | 48px | Height of every Phase 7 priced button, job button, quantity stepper, site selector and fixed-header row; the camp header row |
| 3xl | 64px | Roster row height (name line plus activity line) |

Phase 7 layout dimensions are sums of these tokens. For example, the camp header row is 48 px (4 + 40 + 4), and the content frame of the People, Food sales and Main building tabs is 480 px (528 − 48).

Exceptions:
- The packaged wood button draws at a measured minimum height of 42 px. Every button is sized with the delivered `Flow` rule and is never smaller than `GetCombinedMinimumSize()`. A 48 px slot therefore holds a 48 px button, and a 40 px slot holds a 42 px button.
- The camp header row (tab buttons and **Close camp**) and the site panel header (**Close site**) use the delivered Phase 6 header-row slot. That slot is 40 px at y 4 and draws 42 px tall, to y 46, exactly like the delivered **Close inventory** button. This keeps the Stash coordinates unchanged (see Camp window frame).
- Delivered Phase 6 geometry that Phase 7 reuses unchanged is not re-specified. This covers the 1232 × 528 workspace frame at (24, 112), the 320/432/448 px Stash columns, the 32 px grid cells, the 36–40 px pager and nearby-list controls, the 58 px quick-slot pitch, the 38 px bag title row, the HUD action row at (24, 648, 1232, 48) and the world hint's measured 97 px height.
- Border thickness, bar strokes and authored atlas pixels are drawing geometry, not spacing.

## Typography

| Role | Size | Weight | Line Height | Phase 7 usage |
| --- | --- | --- | --- | --- |
| Body | 16px | 400 | 1.5 | Activities, requirements, reasons, quotes, counts, feedback, clock, world cue labels |
| Label | 20px | 400 | 1.5 | Buttons, tabs, survivor names in roster rows, header counts, role-row prices |
| Heading | 24px | 700 | 1.2 | Panel and column titles, selected survivor name, site title |
| Display | 32px | 400 | 1.2 | Not used in Phase 7 (kept for the delivered Spectating heading) |

Roster group headings use the Body size at weight 700 (16 px bold, line height 1.5) through the theme's `Bold` variation. No other weight or size is introduced. Phase 7 therefore uses three sizes (16, 20, 24) and two weights (400, 700). **Creator decision UA-13 (2026-11-30).**

Wrap reasons and explanations on their backplate; never clip them. A single-line survivor name may ellipsize in a roster row (`TrimEllipsis`) only if its tooltip and the selected-survivor heading show the full name. Integers (money, prices, counts, quantities, tiers, limits) display in full with invariant-culture digits and no grouping or abbreviation, for example `Health 1120 / 1400`. Fractional health and worker-seconds use the Phase 6 rule (up to two decimals, trailing zeros omitted) but are truncated toward zero, so a value below full never reads as full (**Creator decision UA-11 (2026-11-30)**). Bars use the committed fraction, not the rounded text. Countdowns use `m:ss`, rounded up to the next whole second.

## Color

Unchanged from Phase 6 and `ui-kit.json` `palette`. The 60/30/10 split applies to interface surfaces; world art and functional readings keep their own palettes.

| Role | Value | Usage |
| --- | --- | --- |
| Dominant (60%) | `#18252B` | Camp window and site panel interiors at 88% opacity; opaque backplates for the clock, world cues and notices |
| Secondary (30%) | `#35433F` | Roster and food rows, quantity field, bar tracks, theme `secondary` and `selected` fills |
| Accent (10%) | `#F0C46A` | Reserved list below only |
| Destructive | `#B84740` | Not used by any Phase 7 control; it stays reserved for the Phase 6 Drop marker |

Supporting values, all delivered:

| Role | Value | Usage |
| --- | --- | --- |
| Text and essential markers | `#F4F2E8` | All text, glyphs, enabled and disabled button labels, construction/upgrade/rebuild/clearing progress fill |
| Hover / pressed / disabled fill | `#44554F` / `#252F2C` / `#2F3331` | Theme button states |
| Functional health | `#C86C64` | Structure health bars and the paid-repair bar fill |
| Warning emphasis text | `#FFB39E` | The delivered `Emphasize` color (1, 0.70, 0.62): the last 30 s of daylight in the clock, the Danger cue label, a fireside count above its limit |

Accent reserved for:
1. The 4 px outer keyboard focus outline (theme `focus` style).
2. The 4 px left inset of the selected tab, the selected roster row and the selected food row (theme `SelectedButton` / `selected` style).
3. The delivered accent-modulated `NearbyTarget` button on the Stash tab. The site panel's current-site selector uses the same treatment when several sites are in reach.
4. A 2-second highlight of a newly recruited survivor's roster row.

Priced buttons, progress bars, counts and warnings never use the accent. Disabled controls keep cream text on the disabled wood style, and their reason is always written next to them. The one exception is the HUD **Open inventory** button, whose reason is its tooltip (see HUD action row). Color is never the only signal. As in Phase 6, check at least 4.5:1 for text and 3:1 for focus and bar boundaries over the brightest and darkest reference world backgrounds.

## Copywriting Contract

Player-facing copy says **job** for what the specification calls a role. Role names are the configured labels (Unassigned, Gatherer, Hunter, Melee warrior, Warrior archer). **Creator decision UA-10 (2026-11-30).** Money amounts read `{n} money`. Placeholders in braces come from committed state. Every string goes through the TXT-01 message catalog with plural and quantity forms. No gameplay text is baked into art.

| Element | Copy |
| --- | --- |
| Primary CTA (camp) | Opening: **E** at the main building. Tabs: **Stash**, **People**, **Food sales**, **Main building**. Close: **Close camp** (**Creator decision UA-2 (2026-11-30)**) |
| Primary CTA (People) | **Buy recruit · {price} money** |
| Primary CTA (Food sales) | **Sell {quantity} × {food} · {proceeds} money** |
| Primary CTA (sites) | **Build {structure} · {price} money**, **Upgrade to tier {n} · {price} money**, **Repair to full health · {fee} money**, **Rebuild at tier {n} · {price} money**, **Clear trees · {price} money** |
| Site panel close | **Close site** (tooltip and accessible name **Close site**) |
| Job buttons | **{Role} · {price} money**; the current job reads **{Role} · Current job** and is disabled |
| Job requirements | **No tool required** / **Needs a usable bow and arrows** / **Needs a usable one-handed melee weapon** |
| People header counts | **Fireside {count} / {limit}**, **Population {total} / {cap}**, **Your money {money}** |
| Recruit eligible note | **Recruits arrive unassigned with a shirt, trousers and boots.** |
| Recruit blocked | **Fireside full ({count} / {limit}). Complete a main building upgrade or give a survivor a job to free a place.** / **Camp population limit reached ({total} / {cap}).** / **Need {price} carried money; you carry {money}. Withdraw money from the stash first.** |
| Job change blocked | **{name} must return to the main building to change jobs.** / **Controlled by P{n}. Player-controlled survivors cannot change jobs.** / **Fireside full ({count} / {limit}). Unassigning {name} would exceed the fireside places.** / **Need {price} carried money; you carry {money}.** |
| Survivor status line | **Job: {role} · At the main building** / **Job: {role} · Away** / **Controlled by P{n}** |
| Activities (from committed state) | **Idle at the fireside**, **Returning to the main building**, **Depositing cargo**, **Waiting for equipment**, **Collecting equipment**, **Restocking food**, **Restocking arrows**, **Eating**, **Gathering {food}**, **Hunting**, **Delivering food**, **Hauling loot**, **Building {site}**, **Repairing {site}**, **Clearing trees**, **Guarding {wall or the main refuge}**, **Fleeing danger**, **Defending: escape blocked**, **Retreating for the night**, **Controlled by P{n}** |
| Waiting for equipment detail | **Waiting for equipment: {requirement} in the stash.** (the activity text stays exactly **Waiting for equipment**, AC-15) |
| Food list and quote | **Shared stash food**, **Stash money {money}**, row **{food}** with **{stock} in stash · {price} money each**, **Quantity**, **Unit price {price} money**, **Proceeds {proceeds} money**, **Stash money after sale {result}**, **Proceeds go to the shared stash, not your carried money.** |
| Quantity controls | **−**: tooltip and accessible name **Decrease quantity**. **+**: tooltip and accessible name **Increase quantity**. **Max**: visible label **Max**, tooltip and accessible name both **Select all {stock} in stash**, using the current committed stock. The disabled Max at zero stock keeps the same text. |
| Stock clamp (before click, D-13) | **Stash stock changed to {stock}. Quantity reduced to {stock}.** |
| Site status | **{Structure} · Tier {n} · {tier name}**, **Health {current} / {maximum}**, **Unfinished frame: no border, archers or capacity until complete.**, **Archers {n}**, **Attached archers {n} (share the main building's health)**, **Fireside places {n}**, **Stash pages: unlimited**, **Workers {n} / {max}** |
| Paid order lines | **Paid construction · {done} / {total} worker-seconds**, **Paid upgrade to tier {n} · {done} / {total} worker-seconds**, **Paid rebuild at tier {n} · {done} / {total} worker-seconds**, **Paid clearing · {done} / {total} worker-seconds**, **Paid repair · Health {current} / {maximum}** |
| Order explanations | Upgrade: **Tier {old} stays active until the upgrade finishes. Completion restores full health.** Repair: **Fixed fee, paid once. Workers repair to full health, including new damage, at no extra charge.** Rebuild: **Rebuilds directly at tier {n}. No border or archers until finished.** Clearing: **Opens the building sites behind these trees. No wood is produced; food plants stay.** |
| Site waiting reasons (D-18) | **Waiting for an unassigned worker.** / **Paused: danger nearby.** / **Paused for the night.** / **Paused: no safe route.** |
| Site blocked | **Requires a completed main building at tier {n}.** / **Trees block this site. Clear them first.** / **Unreachable: an active portal blocks the route.** / **A paid order is already in progress here.** / **Already at full health.** / **Highest tier reached.** / **Destroyed. Rebuild it first.** / **Need {price} carried money; you carry {money}.** |
| World cue labels | Work bar: **Building**, **Upgrading**, **Rebuilding**, **Clearing**, **Paid repair**. Waiting marker: **Waiting**. Civilian interruption: **Danger**, **Nightfall** |
| HUD clock | **Day {n} · Night in {m:ss}** / **Day {n} · Dawn in {m:ss}** (**Creator decision UA-5 (2026-11-30)**) |
| World hint addition | **Main building in reach (E).** / **{site} in reach (E).** (**Creator decision UA-6 (2026-11-30)**) |
| HUD Open inventory while a panel captures input | Disabled. Tooltip and accessible description **Close the camp first (I).** while the camp window is open, **Close the site first (I).** while a site panel is open. Otherwise it is enabled with the delivered tooltip **Open inventory (I)** |
| Pending | **Opening camp…**, **Recruiting…**, **Changing job…**, **Selling…**, **Placing order…** |
| Success (2 s, in the panel's feedback line) | **{name} joined the camp.** / **{name}: job set to {role}.** / **Sold {quantity} × {food} for {proceeds} money. Proceeds are in the stash.** / **Order placed. Unassigned workers start when it is safe.** / **{Structure} tier {n} complete. Full health restored.** / **Repair complete. Full health.** |
| Empty state heading | People, nothing selected: **No survivor selected.** Food sales, all stock zero: **No food in the shared stash.** Selected food at zero: **No {food} in the stash.** Site with no order: **No paid work order.** |
| Empty state body | People: **Select a survivor to see their job, activity and job prices.** Food sales: **Deposit berries, fruit or meat in the stash, then sell them here.** Main building tab or site panel with no available action: **Full health at the highest tier. Nothing to buy here now.** (located in the Orders block area; see Main building tab and site panels) |
| Error state (post-click rejection) | Lost race or stale state: **{Action} not completed: {current reason}. No money was spent.** Stale sale (D-14): **Sale not completed: the stash now has {stock} × {food}. No food or money moved. Check the new quote and press Sell again.** Destroyed during an order: **Destroyed. The paid order ended without a refund.** Invalid quantity: **Enter a whole number from 1 to {stock}.** Recoverable view failure: **Camp unavailable. Reopen it to try again.** |
| Access closed | **Main building out of reach. Move closer and press E to reopen the camp.** / **{site} is out of reach. Move closer to reopen.** / **{name} is no longer in the camp. Choose another survivor.** |
| Destructive confirmation | None. Phase 7 adds no destructive action. Purchases and Sell submit directly from their priced buttons with no confirmation dialog (D-11, D-12). The visible price and action are the purchase step, and a rejected request changes nothing. |

Every rejection that follows a click states that nothing was charged or moved: **No money was spent.**, or for sales **No food or money moved.** (**Creator decision UA-12 (2026-11-30)**). Disabled-state reasons shown before a click do not.

## Layout and Interaction

All coordinates are logical pixels at the 1280×720 reference canvas (expand stretch, as delivered). Panel-local coordinates are given where stated.

### Screen bands at 1280×720

| Band | Screen frame | Owner |
| --- | --- | --- |
| HUD top band | y 0–112 | Delivered vitals, money, load and modifiers (x 24–628, y 24–110), HUD notice slot (24, 76, 580, 36, z 52), the Phase 7 clock (636, 8, 290, 24), the moved world hint (636, 36, 290, 97, hidden while any panel is open) and the delivered LAN roster (936, 4, 320) |
| Panel band | y 112–640 | Camp window, site panel, Stash bag windows and item menus. World cues stay within (24, 136, 1232, 504), i.e. y 136–640 |
| Gap | y 640–648 | Empty (8 px) |
| HUD action row | (24, 648, 1232, 48) | Delivered hands, ready arrows, food slots 1–4, **Open inventory** (660, 648, 170, 48) and the action notice (842, 648, 414, 48). It stays visible and uncovered at all times (**Creator decision UA-1 (2026-11-30)**: UA-1 rejected) |

No Phase 7 surface, overlay or cue may draw into the action row's rectangle. This band layout is the delivered Phase 6 workspace rule ("between y 112 and y 640"), applied to every Phase 7 surface.

### Primary visual anchors

| Surface | Focal point |
| --- | --- |
| Stash tab | The shared stash grid with its accent `NearbyTarget` title button (the delivered Phase 6 anchor) |
| People tab | The fixed header's **Buy recruit · {price} money** button and the counts beside it. The selected survivor's job buttons are the secondary anchor |
| Food sales tab | The **Sell** button with the **Proceeds** line directly above it in the quote column |
| Main building tab | The paid-work block in the Status column (**Paid work** title, order line, progress bar, workers and waiting reason). With no active order, the first priced order button in the Orders column |
| Site panel | The same paid-work block at the top of its stacked column. With no active order, the first priced order button |
| World | The live survivor. World cues are compact secondary markers |

### Delivered building blocks to reuse

| Block | Source | Use in Phase 7 |
| --- | --- | --- |
| `Surface` (wood `PanelContainer` style plus a `#18252B` backing inset 8 px at a given opacity) | `FoundationInventoryWorkspace.Layout.cs` | Camp window and site panel at 0.88; backplates at 1.0 |
| `Bounds()` = (24, 112, max(320, width − 48), max(240, height − 192)) | same file | The camp window frame, which is exactly the Phase 6 workspace frame |
| `Flow`, `Caption`, `ButtonAt`, `LabelAt` (heading = 24 px, `VariationEmbolden` 0.5), `TextLine`, `ScrollFlow`, `Compact` | same file | Real-size row layout, unwrapped captions, scrolling lists |
| External Stash columns, pager, nearby selector, bag windows, quick-slot targets | `FoundationInventoryWorkspace*.cs` | The Stash tab, with the four header-row changes listed below |
| `FoundationInput.IWorkspace` (`CapturesWorld`, `Handle(Interact/Inventory/Escape)`) and `FoundationInput.SetContext` | `FoundationInput.cs`, `FoundationWorldInput.cs` | Input capture and held-key clearing for the camp window and site panel |
| HUD vitals, money, damage tint (z 58), notice slot (24, 76, 580, 36, z 52) | `FoundationHud.Live.cs`, `FoundationInventoryWorkspace.Layout.cs` | Stay visible in the top band while panels are open. The notice slot carries the access-closed notices |
| HUD action row (`Actions`, `BottomWide`, offsets −72/−24) with `OpenInventory` and its delivered `browsing` disable | `FoundationHud.Live.cs` | Stays visible and live under every Phase 7 panel (see HUD action row) |
| `SelectedButton` theme variation, `TabBar`/`ItemList` styles, `focus` style | `InspectionTheme.tres` | Tabs, roster rows, food rows, focus outline |
| World hint text | `FoundationCoordinator.WorldHint` | Reach line for the main building and sites |

### Opening and closing

- **E** within the configured 4 u main-building interaction range opens the camp window on **Stash**, every time (D-01). The main building takes precedence over any site in reach. **Creator decision UA-3 (2026-11-30).**
- When no panel is open, **I** keeps opening the Phase 6 own-inventory workspace. While the camp window is open, **I** or **Close camp** closes it, and **E** is consumed with no effect. While a site panel is open, **I** or **Close site** closes it.
- **Escape** order: cancel a drag or split field, then dismiss an item menu or the active bag window, then leave an editing quantity field (restoring its last valid value), then close the camp window or site panel. The run menu opens only on a further Escape (D-03, E168).
- Loss of main-building access closes the window and shows the access-closed copy in the HUD notice slot. The controller's death closes the window and the site panel silently, with no access-closed copy (07-CONTEXT D-29, which supersedes the death half of this rule). Nonlethal damage keeps it open, with the damage tint and health pulse drawn above it (D-05).

### Camp window frame (D-01, D-02, Creator decision UA-1 (2026-11-30))

- One `Surface` at screen (24, 112, 1232, 528), 0.88 opacity, on the inventory layer (z 50). This is exactly the delivered Phase 6 workspace frame (`Bounds()`). It ends at y 640, 8 px above the HUD action row. The frame stays the same for every tab.
- **Header row**, window-local y 4–46 (the delivered Phase 6 header-row slot):
  - **Close camp** is right-aligned at y 4 in a 40 px slot with an 8 px right margin. It uses the delivered **Close inventory** rule: left = 1232 − 8 − max(width, combined minimum width).
  - The four tab buttons sit in one `ButtonGroup` as toggle buttons using the `SelectedButton` variation at 20 px, at y 4 in 40 px slots, 8 px apart. They are right-aligned so the last tab ends 8 px before **Close camp**. The strip's left edge is closeLeft − 8 − Σ max(width, minimum width) − 3 × 8, and the tabs are then placed left to right with `Flow`. At the reference font this puts the strip at about x 597–1078 and **Close camp** at about x 1086–1224. The values are measured at run time, never hard-coded.
  - The tab strip and **Close camp** never move between tabs.
- **Why the tabs share the Stash header row.** The frame between the HUD top band and the action row is exactly the 528 px Phase 6 frame. The delivered Stash content already uses it to y 510, with all eleven equipment slots, the quick-slot row at y 464, and the full 10×10 stash page in a 326 px scroll (y 132–458) as the Phase 6 contract requires. A separate 48–56 px tab row above the Stash would push the quick slots out of the frame and cut the 10×10 page. The camp tabs therefore take the Stash's own header row, where the delivered **Close inventory** button already sat. Every Stash coordinate below the headings stays unchanged.
- **Tab content frames.**
  - The Stash tab uses window-local coordinates directly, i.e. the delivered Phase 6 coordinates.
  - People, Food sales and Main building use the window-local content frame (0, 48, 1232, 480), screen y 160–640. Their content-local elements end by y 464, keeping the 16 px clear band above the frame edge.
  - On those three tabs, the header row left of the tab strip stays empty.
  - Only the active tab's content exists. The other tabs' controls are removed, not hidden behind it.
- Initial focus goes to the active tab button. Tab and Shift+Tab move through the tab strip, then **Close camp**, then the content in layout order. Enter and Space activate. Focus returns to the tab button when its content is rebuilt.
- **Tab wrap (07-CONTEXT D-38, 2026-12-04).** Tab past the last control wraps to the first focus stop, the first camp tab, and Shift+Tab from the first focus stop wraps to the last control. Keyboard focus never leaves the open window: the HUD **Open inventory** button is not a focus stop while the window is open (see HUD action row). The site panel wraps the same way, between **Close site** and its last control.

### Stash tab (D-01, D-04)

The Phase 6 external-access layout is drawn in the camp window at its delivered window-local coordinates. It keeps the 320 px equipment, 432 px carried-storage and 448 px external columns, the 11 equipment slots from y 44, the quick slots 1–4 at (16 + (n − 1) × 58, 464, 52, 46), the feedback line at (336, 464), the `NearbyTarget` button at (800, 46, 414, 40), the stash pager at y 90, the stash grid scroll (800, 132, 414, 326) showing the full 10×10 page, and the nearby feedback at (800, 460, 414, 49). The shared stash is preselected as the nearby target, and the delivered nearby selector still lists other reachable inventories.

Exactly four changes from the delivered workspace, all in or next to the header row:
1. **Close inventory** is not built on this tab. **Close camp** takes its place in the header row (**Creator decision UA-2 (2026-11-30)**).
2. The **Nearby inventories** heading (800, 4, 235, 36) is not built, because the tab strip occupies its row. The accent `NearbyTarget` button directly below names the selected inventory.
3. The **Carried storage** heading is built at (336, 4) as an unwrapped `Caption` at its measured text width, 36 px high, 24 px bold. It always ends at least 16 px before the tab strip's left edge. If a translated label would cross that line, the heading uses `TrimEllipsis` and carries its full text as a tooltip. The **Equipment** heading (16, 4, 300, 36) is unchanged.
4. In nearby-list mode, the **Choose a nearby inventory** label moves from y 42 to (800, 46, 414, 38), so it starts below the 42 px tab buttons. The `NearbyChoices` scroll keeps its delivered y 85.

Other rules:
- Bag windows and item menus clamp to screen (24, 160, 1232, 480), i.e. below the header row and above y 640, instead of the full Phase 6 bounds. They can never cover a tab, **Close camp** or the HUD action row.
- Leaving Stash cancels any drag, split or preview under the ordinary inventory rules, closes every bag window and its descendants, and remembers their positions by instance ID for the session. Returning to Stash leaves them closed until reopened.

### People tab (D-06 to D-09)

Content-local regions (content frame origin at screen (24, 160)):

| Region | Frame | Contents |
| --- | --- | --- |
| Fixed header row | (16, 0, 1200, 48) | **Buy recruit · {price} money**, then `Flow`ed 20 px captions, 24 px apart since quick 261222-i0x, **Fireside {count} / {limit}**, **Population {total} / {cap}**, **Your money {money}** |
| Header reason line | (16, 56, 480, 48) | Two 24 px Body lines above the roster: the blocking reason, the recruit eligible note, or recruit feedback |
| Roster | (16, 112, 480, 352) | `ScrollContainer` with `follow_focus`; grouped list |
| Selected survivor | (512, 56, 704, 408) | `ScrollContainer` with the detail block |

The header row never scrolls. A fireside count above its limit (involuntary overflow, AC-13) shows in the warning emphasis color. If the header reason needs more than two lines, the line grows to its real wrapped height and the roster's top moves down by the same amount, so the roster shrinks and scrolls. Text never clips or overlaps the roster.

Roster: six groups in fixed order, **Unassigned**, **Gatherers**, **Hunters**, **Melee warriors**, **Warrior archers** and **Controlled by players**.
- Each group has a 40 px group heading **{group} · {count}** in 16 px bold.
- All five job groups are always shown, including a count of 0 with no rows. The controlled group lists player-controlled survivors. **Creator decision UA-8 (2026-11-30).**
- Within a group, rows are ordered by displayed name (invariant culture), then by stable survivor ID. Equal names get a ` · {n}` suffix numbered in stable-ID order.
- Each row is a 64 px toggle button (the `SelectedButton` variation), 4 px apart: the survivor name at 20 px on top and the current activity at 16 px below.
- Selection is kept by survivor ID across updates, and the scroll position is kept. A newly recruited survivor's row gets the 2-second accent highlight without taking the selection.

Selected survivor, detail-local:

| Element | Frame |
| --- | --- |
| Name heading (24 px bold, full name) | (0, 0, 704, 36) |
| Status line | (0, 40, 704, 24) |
| Activity line | (0, 64, 704, 24) |
| Job reason or feedback (two lines) | (0, 92, 704, 48) |
| Five job rows, 48 px each, 4 px apart | from y 144 to y 400: button (0, y, 320, 48), requirement text (336, y, 368, 48) |
| Empty state (nothing selected) | Heading at (0, 0, 704, 36), body at (0, 40, 704, 48) |

Job buttons stay visible with their prices and requirements in every state, and all five fit inside the 408 px detail without scrolling at the reference font. Away and controlled survivors get every job button disabled, with the specific reason in the reason line, updated live as the survivor's state changes (D-08). The current job button is disabled and reads **{Role} · Current job**.

### Food sales tab (D-10 to D-14)

| Region | Frame (content-local) | Contents |
| --- | --- | --- |
| Food list column | (16, 0, 480, 464) | Heading **Shared stash food** (0, 0, 480, 36); **Stash money {money}** (0, 40, 480, 24); three 48 px food rows 8 px apart at y 80, 136 and 192, in the fixed order Berries, Fruit, Meat: 32 px item icon, **{food}**, **{stock} in stash · {price} money each**. Empty state (all stock zero): heading (0, 256, 480, 36), body (0, 296, 480, 48) |
| Quote column | (512, 0, 704, 464) | Heading **Sell {food}** (y 0, h 36); **In stash {stock}** (y 40); quantity row (y 72, h 48); unit price, proceeds and stash-money-after lines (y 136, 3 × 24); Sell button (y 224, h 48); proceeds note (y 280, h 24); feedback, stock-clamp line or selected-food empty heading (y 312, h 72) |

Quantity row:
- Controls, laid out with `Flow`: **Quantity** caption, **−** (48 × 48), digits-only `LineEdit` (96 × 48, `SelectAllOnFocus`), **+** (48 × 48), **Max**.
- **−** is disabled at 1. **+** and **Max** are disabled at the current stock.
- Typing a value outside 1 to stock shows the invalid-quantity copy and disables Sell until the value is valid.
- Enter in the field applies the value; it never sells. Digits typed while the field has focus act only on the field.

Default selection: the first food with stock in list order, else Berries. The initial quantity is 1, or 0 with all quantity controls disabled when the stock is zero. **Creator decision UA-9 (2026-11-30).** Rows with zero stock stay selectable.

The quote updates live:
- When the stock falls below the selected quantity before a click, the quantity drops to the stock, the proceeds and resulting money update, and the stock-clamp line appears (D-13).
- At zero stock, Sell is disabled with **No {food} in the stash.**
- Sell submits exactly the visible quantity, unit price and proceeds, including a quantity chosen with Max.
- A stale or losing click is rejected unchanged. It shows the current values with the stale-sale copy and needs a new click (D-14).
- Nothing ever sells silently at a revised quantity or price.

### Main building tab and site panels (D-12, D-15, D-16, D-18)

Main building tab, content-local:

| Column | Frame | Contents, top to bottom (column-local) |
| --- | --- | --- |
| Status | (16, 0, 584, 464) | Heading **Main building** (0, 0, 584, 36); tier line (0, 40, 584, 24); health line (0, 64, 584, 24); 16 px health bar (0, 92, 584, 16); benefit lines from y 116 (fireside places, unlimited stash pages, attached archers at tier 3; 3 × 24); **paid-work block**: **Paid work** at 20 px (0, 196, 584, 32), order line (0, 232, 584, 24), 16 px progress bar (0, 260, 584, 16), **Workers {n} / {max}** (0, 280, 584, 24), waiting reason (0, 308, 584, 48). With no order, **No paid work order.** takes the order-line position and the bar, workers and reason are not built |
| Orders | (616, 0, 600, 464) | Heading **Orders** (0, 0, 600, 36). At most three blocks (one per available action: upgrade, repair, rebuild) from y 44, at a 112 px pitch, so the last block ends at y 380, above the feedback line: full-width 48 px priced button at the block top, then its explanation or disabled reason in two 24 px lines 4 px below, then 8 px before the next block. Feedback line at (0, 416, 600, 48). With no available action, the empty-state body **Full health at the highest tier. Nothing to buy here now.** sits at (0, 44, 600, 48), the first block's position, in two 24 px Body lines |

Wall, tower and tree-clearing sites open with **E** in a right-docked site panel. **Creator decision UA-4 (2026-11-30).**
- **Frame:** one `Surface` at screen (808, 112, 448, 528), 0.88 opacity, z 50. It ends at y 640, so the HUD action row below it stays visible and uncovered, and it leaves the left 784 px of the world visible.
- **Behavior:** it captures input exactly like the camp window and closes on Escape, **I**, **Close site** or loss of access.

Site panel, panel-local layout:
- **Header row** (y 4–46): the site title heading at (16, 4), 36 px high, as an unwrapped 24 px bold `Caption`, ellipsized with a full-text tooltip if it would reach **Close site**. **Close site** is right-aligned at y 4 in a 40 px slot with an 8 px right margin.
- **Site selector**, only when several sites are in reach: the accent-modulated current-site button at (16, 52, 416, 48). It toggles a site list, as the delivered nearby selector does.
- **Body:** a `ScrollContainer` at (16, 108, 416, 348), or (16, 52, 416, 404) with one site. It holds, in one 416 px column:
  1. the status lines;
  2. the paid-work block (the focal point; with no order, **No paid work order.**);
  3. the **Orders** heading and blocks. With no available action, the empty-state body **Full health at the highest tier. Nothing to buy here now.** takes the first order block's position directly under the **Orders** heading.
- **Feedback line:** (16, 464, 416, 48), ending at y 512.

Rules for both:
- Only actions that are possible for the site's current state appear. A blocked action keeps its button disabled with its specific reason (prerequisite, locked trees, active portal, order in progress, full health, highest tier, destroyed, money).
- A repair quote shows the fixed fee and the full-health goal. No extra-charge, top-up, pause or maintenance control exists (AC-40).
- During an upgrade the status column describes the old tier as active. An unfinished frame shows the frame line and no benefits.
- The health bar and the paid-repair line may fall after damage and rise with repairs (D-16).

### HUD action row while a panel captures input (D-03)

The action row stays where it is delivered, at (24, 648, 1232, 48), visible and live while the camp window or a site panel is open.

| Element | State while the camp window or a site panel captures input |
| --- | --- |
| Left hand, Right hand, Ready arrows, Slot 1–4 tiles | Visible and updated live from committed state: held items, condition bars, arrow counts, food references and the food cooldown sweep. They are display-only, as delivered (mouse-ignored, with no click action), so they get no disabled styling |
| Quick-food keys 1–4 | Blocked (D-03). The panel consumes them with no effect and no notice, exactly as the delivered workspace does. If a digit field has focus (Food sales quantity, Stash page number), the digit goes only to that field. On the Stash tab, carried food can still be eaten with the item menu's **Consume** |
| **Open inventory** | Disabled (the delivered `browsing` disable, with focus released), and not a keyboard focus stop, so Tab wraps inside the panel (D-38). Tooltip and accessible description **Close the camp first (I).** or **Close the site first (I).** It is re-enabled with **Open inventory (I)** and its delivered focus behaviour when the panel closes. It is never interactive while a panel is open |
| Action notice (842, 648, 414, 48) | Visible. It keeps showing any delivered two-second notice already running. Attacks and quick-food keys are captured, so no new action notice starts while a panel is open |

The transparent full-viewport input-capture layer (delivered `InventoryWorkspace`, `MouseFilter.Stop`) also covers the action row, so no click there reaches gameplay. It draws nothing, so it is not a cover.

**Settled-view rule.** With the camp window on any tab, or with a site panel open, the settled-view check treats the HUD action row as **visible and uncovered**:
- Every tile and **Open inventory** is built, fully inside the viewport, and intersects no drawn Phase 7 surface. Drawn surfaces are the camp window, site panel, bag windows, item menus, split field, world cues and backplates.
- The only element allowed over the row is the transparent capture layer.
- Hover tooltips and the delivered focus details are transient, not settled, and are excluded as in Phase 6.

### World cues (D-15 to D-18)

Draw world cues on a screen-space overlay above world art, below the HUD (z under 15) and below every panel. Position each cue from the site's or NPC's authored top anchor with an 8 px gap, clamped inside (24, 136, 1232, 504). That box keeps cues out of the HUD top band, the world hint and the action row. Cues take no input.

| Cue | Shown when | Appearance |
| --- | --- | --- |
| Work bar | A site has a paid order with at least one contributing worker, and the local controlled survivor is within 20 u. **Creator decision UA-7 (2026-11-30)** | Opaque `#18252B` backplate, 96 × 40: label (16 px) above an 80 × 8 bar on a `#35433F` track. Construction, upgrade, rebuild and clearing fill with `#F4F2E8` by worker-second fraction. **Paid repair** fills with `#C86C64` by current / maximum health (**Creator decision UA-13 (2026-11-30)**) |
| Waiting marker | Same range; a paid order has no contributing worker | 96 × 32 backplate: `status.waiting` glyph (16 px) and **Waiting**. The specific reason stays in the site panel (D-18) |
| Civilian interruption | A civilian inside the local camera view stops work for danger or nightfall | 96 × 32 backplate above the NPC for 2 s: `status.warning` and **Danger** (warning emphasis text), or `status.waiting` and **Nightfall**. Shown once per committed interruption event; the retreat animation carries the rest (D-17) |

Republished or reinstalled state never replays a one-shot cue.

### HUD clock and night warning (Creator decision UA-5 (2026-11-30))

- A new clock label sits at (636, 8, 290, 24) on an opaque `#18252B` backplate (z 15, with the HUD). It reads **Day {n} · Night in {m:ss}** in daylight and **Day {n} · Dawn in {m:ss}** at night.
- In the last 30 s of daylight the clock text switches to the warning emphasis color and gains the `status.warning` glyph. At nightfall the AU-20 cue plays once. The clock sits in the top band, above every panel's top edge (y 112), so the night warning stays visible with any panel open (AC-41).
- The delivered world hint moves from y 7 to (636, 36, 290, 97), under the clock. It keeps its 290 px width and its measured four-line budget, ending at y 133. It stays hidden whenever a workspace, the camp window or a site panel is open.
- Collision check at 1280×720:
  - Clock and hint (x 636–926, y 8–133) are clear of the vitals group (x ≤ 628) and the LAN roster (x ≥ 936).
  - The hint is hidden whenever a panel opens at y 112. World cues start at y 136.
  - The action row (y 648–696) is clear of both.

### Transactions, pending and live updates

- One click submits one request. While it is in flight, the button shows its pending label and ignores repeated presses. The last committed projection stays visible.
- Success, rejection and pending feedback stay in the affected panel's feedback line. Successes clear after 2 s. Rejections stay until the next interaction there or until the panel closes, matching Phase 6.
- Payment uses only the acting player's carried money. Stash, NPC, corpse and other players' money never cover a shortfall, and the money reason names carried money.
- Audio follows committed events only:
  - AU-16 for payments and sale proceeds;
  - AU-17 for a recruit or job assignment;
  - AU-14 for order start and completion;
  - AU-12/AU-13 for world work;
  - AU-20 for day and night;
  - AU-26 for tab and button interaction;
  - AU-25 for a rejected action.

  No sound plays for failed or duplicate requests.
- Spectators have no camp window or site panel; death closes them (AC-41).

## UI Considerations

Applicable state considerations resolved: 24 covered, 0 backstop, 0 unresolved. The copy for each state is in the Copywriting Contract.

| Category | Element(s) | Status | Resolution / Reason |
| --- | --- | --- | --- |
| empty | People roster and detail | ✅ covered | All five job groups show with count 0 and no rows. With nothing selected, the detail shows the no-selection heading at (0, 0) and body at (0, 40). |
| empty | Food sales | ✅ covered | When every stock is zero, the no-food heading and body show under the food rows at (0, 256) and (0, 296). Rows stay listed at 0, and Sell and the quantity controls are disabled. |
| empty | Site panel and Main building tab | ✅ covered | With no order, the no-order line takes the order-line position in the paid-work block. With no available action, the nothing-to-buy body takes the first order block's position in the Orders area. |
| loading | Camp window and site panel open | ✅ covered | Before the first projection the content shows **Opening camp…**; no previous contents are reused. |
| loading | Purchases, job changes and sales | ✅ covered | The pressed button shows its pending label, duplicates are ignored, and the last committed projection stays until the result. |
| error | Purchase or job-change rejection | ✅ covered | The feedback line shows the current reason followed by **No money was spent.**, and the panel refreshes to current values. |
| error | Stale sale | ✅ covered | The stale-sale copy shows the current stock and quote. Food and money are unchanged, and Sell needs a new click. |
| error | Invalid quantity | ✅ covered | The field shows the whole-number message, and Sell stays disabled until the value is from 1 to the stock. |
| error | Access loss or recoverable failure | ✅ covered | The window or panel closes with the access-closed copy in the HUD notice slot; a recoverable failure offers reopening. |
| populated | All camp tabs and the site panel at 1280×720 | ✅ covered | All content stays within y 112–640: the header row, roster, detail, food list, quote, status and order blocks are fully visible without overlap. The settled-view check passes with the HUD action row visible and uncovered. |
| populated | World cues | ✅ covered | Work bars, waiting markers and interruption cues draw above their anchors, inside (24, 136, 1232, 504), below the HUD and panels and clear of the action row. |
| partial | HUD action row while a panel captures input | ✅ covered | Tiles stay visible and live. Quick-food keys are consumed with no effect. **Open inventory** is disabled with **Close the camp first (I).** or **Close the site first (I).** |
| partial | Job buttons for away or controlled survivors | ✅ covered | Prices and requirements stay visible. The buttons are disabled with the specific live reason and enable when the survivor returns. |
| partial | Fireside overflow | ✅ covered | A fireside count above its limit shows in warning emphasis. Buy recruit and unassigning stay disabled with the fireside reason. |
| partial | Paid repair under further damage | ✅ covered | The repair bar and health line fall with damage and rise with repairs. No new fee is shown during the active order. |
| partial | Upgrade in progress and unfinished frame | ✅ covered | The status column keeps the old tier's benefits during an upgrade. A frame shows the no-benefit line. |
| overflow | Roster of up to 100 survivors | ✅ covered | The roster scrolls locally with focus following. The fixed header and detail stay in place. |
| overflow | Detail, site panel body and reasons | ✅ covered | Long content scrolls inside its column. The action buttons and the feedback line stay reachable, and a long header reason grows and pushes the roster down instead of clipping. |
| zero-one-many | Survivors, foods and sites in reach | ✅ covered | One survivor or site is selectable by identity. Equal names get a stable ` · {n}` suffix. Several sites in reach show the site selector. |
| zero-one-many | Stock, money and counts at boundaries | ✅ covered | Quantity 1, stock exactly at the selection, money exactly at the price and the last fireside place all enable; one below disables with the reason. |
| long-text | Survivor names | ✅ covered | Roster rows ellipsize with a full-name tooltip. The detail heading wraps the full name. |
| long-text | Tab labels, Carried storage heading and site title | ✅ covered | Tabs and **Close camp** grow from their real minimum size and stay right-aligned. The Carried storage heading and the site title ellipsize with a full-text tooltip before they reach the tab strip or **Close site**. |
| long-text | Reasons, explanations and expanded translation text | ✅ covered | Text wraps on its backplate. Buttons and captions grow from their real minimum size through `Flow`, and nothing clips. |
| long-text | Unicode labels | ✅ covered | Configured names such as Élodie and Jérôme render exactly through the fallback font and never affect identity comparison (AC-46). |

## Verification handoff

At 1280×720 on the development OS, exercise:
- the camp window on all four tabs, including the header row (tab strip, **Close camp** and the Stash headings) and the HUD action row staying visible and uncovered under every tab and under the site panel;
- quick-food keys and **Open inventory** while a panel captures input;
- the Stash bag-window and item-menu clamp below the header row, and the bag-window rules on leaving and returning to Stash;
- Escape order, held-key and click capture, damage over the window, and the night warning over the window;
- the People header and grouped roster with away, controlled, waiting and overflow states;
- the food quote with typing, +/−, Max, live clamp and a stale-sale race;
- every site and Main building order state, including paid repair under damage and the empty Orders state;
- the world work bar, waiting marker and interruption cues.

Run them through production input on the solo game and on rendered LAN with a host and one guest under D-49. The four-player rendered variants stay Phase 11 cases.

Import the six Phase 7 rows of the [asset handoff register](../../../src/godot-game/tools/asset-pipeline/handoff.json) (`UIH.UI-FORMS-CONTROLS.empty`, `.loading`, `.error`, `.partial`, `.overflow`, `.long-text`) and observe them on the production camp surfaces. Follow the [local testing strategy](../../../docs/workflow/local-testing.md): whole-phase implementation and code review first, then the selected rendered groups.

## Registry Safety

| Registry | Blocks Used | Safety Gate |
| --- | --- | --- |
| none | none | not applicable: project-authored Godot controls and packaged Phase 4 resources only |

## Checker Sign-Off

- [ ] Dimension 1 Copywriting: PASS
- [ ] Dimension 2 Visuals: PASS
- [ ] Dimension 3 Color: PASS
- [ ] Dimension 4 Typography: PASS
- [ ] Dimension 5 Spacing: PASS
- [ ] Dimension 6 Registry Safety: PASS
- [ ] Dimension 7 Inventory Provenance: PASS

**Approval:** pending

## Creator decisions on the open choices (2026-11-30)

| ID | Choice put to the creator | Creator answer, 2026-11-30 |
| --- | --- | --- |
| UA-1 | Camp window spanning y 112–696 with the HUD action row hidden while it is open | **Rejected.** The action row stays visible and usable. The camp window is the Phase 6 frame (24, 112, 1232, 528), ending at y 640. The tabs and **Close camp** share the Stash header row, and the other tabs use a 480 px content frame. Panels capture input over the row: tiles stay live, quick-food keys are consumed, and **Open inventory** is disabled with its reason as tooltip |
| UA-2 | **Close camp** replaces the Phase 6 **Close inventory** button on the Stash tab | Accepted |
| UA-3 | **E** at the main building opens the camp window and wins over sites in reach; **I** keeps opening own inventory and closes the camp window | Accepted |
| UA-4 | Wall, tower and clearing sites use a right-docked 448 × 528 site panel with the camp window's input capture and a site selector when several sites are in reach | Accepted. The panel ends at y 640 and leaves the action row visible. Its close button reads **Close site** |
| UA-5 | HUD clock at (636, 8, 290, 24) with a 30 s night warning; world hint moved to y 36 | Accepted. It is checked clear of the action row, the panels and the LAN roster |
| UA-6 | World hint says **Main building in reach (E).** or **{site} in reach (E).** | Accepted |
| UA-7 | Work bars and waiting markers within 20 u of the local survivor; 2 s civilian interruption cues for civilians in the camera view | Accepted |
| UA-8 | All five job groups always shown, plus a sixth **Controlled by players** group; rows sort by name, then stable ID, with ` · {n}` for equal names | Accepted |
| UA-9 | Food sales selects the first food in stock and starts at quantity 1 | Accepted |
| UA-10 | Player-facing copy says **job** instead of **role** | Accepted |
| UA-11 | Fractional health and worker-seconds truncated to two decimals | Accepted |
| UA-12 | Every rejection after a click ends with **No money was spent.** (sales: **No food or money moved.**) | Accepted |
| UA-13 | Roster group headings use 16 px bold; construction progress fills cream and paid-repair progress fills with the health color | Accepted |
