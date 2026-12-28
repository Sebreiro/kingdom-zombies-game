---
phase: "08"
slug: "zombie-campaign-and-outcomes"
status: approved
reviewed_at: 2026-12-22
shadcn_initialized: false
preset: none
created: "2026-12-22"
revised: "2026-12-23"
---

# Phase 08 — UI Design Contract

## Authority and delivery boundary

Sources, strongest first:

1. [08-SPEC.md](08-SPEC.md): R14–R21 with AC-35 to AC-53. It is locked and wins over everything else.
2. [08-CONTEXT.md](08-CONTEXT.md): creator decisions D-08 to D-12.
3. [08-DECISIONS.md](08-DECISIONS.md): U-02, U-03, U-04, U-07, U-10, U-12, U-15, U-17, U-18, U-34, U-35, U-39 and U-49.
4. [Game specification §§3.4, 13 and 17.6](../../../specs/0.1/initial-spec.md) and the [asset plan](../../../specs/0.1/assets-and-resources.md).

This contract extends the delivered Phase 6 and Phase 7 interface ([07-UI-SPEC.md](../07-camp-economy-and-development/07-UI-SPEC.md)). Where an older contract and the delivered code differ, the code governs.

Not in this phase: saving, loading, late join and the complete settings and text catalog (Phase 9); four-player window runs (Phase 11).

Pull request #36 is merged into this branch. It added an in-run menu on Escape, a bag that takes 0.55 s to open, the bow draw, the held attack and the character sounds. This contract calls it "#36". Its menu keeps its own look and texts; the rules here say how it works together with the campaign screens (U-34).

Pull request #38 gave the screens inside a run a new look and lets the inventory and the camp window cover the whole screen (section 17.6 of the specification). The campaign surfaces follow it (U-49). This contract calls these two layers **full screens**. The construction site panel is no full screen. Pull request #40 placed the notice "Control transferred" below the world hint, draws characters and corpses in one own layer, and gave blows on walls and buildings a sound.

**Never shown.** No notice, banner, sound, countdown or marker announces retaliation, portal defenders or a coming wave. A destroyed portal gives no message. The open, warning and spawning looks of a portal are never drawn.

**State only.** Every view is a function of the latest accepted state. A repeated message, a restore or a new observer shows the right picture and never replays an effect, a card or a sound.

Choices that upstream left open are marked **UA-n**. They are assumptions made in an unattended run, listed with reasons in [Assumptions](#assumptions). They are separate from the UA numbers of Phase 7.

All positions are calculated from the current layout code for a 1280×720 view. No window was opened. [Rendered checks](#rendered-checks) lists what a calculation cannot prove.

## Design System

| Property | Value |
| --- | --- |
| Tool | none |
| Preset | not applicable (native Godot 4.7.2 / C# project; no web UI) |
| Component library | none; Godot Controls, the packaged Theme and the project's layout helpers |
| Icon library | Markers and world parts in [world.json](../../../src/godot-game/game/content/packs/world.json): `portal-map`, `portal-map-ruin`, `camp-map`, `moon`, `cloud`, `banner-pole`, `banner-0` to `banner-5`. Player shapes and colours in [player-identities.json](../../../src/godot-game/game/content/packs/player-identities.json). Packaged `status.*` glyphs for warning and waiting |
| Font | The font of the theme, bold through its `Heading` variation, glyph fallback `Fallback.ttf`. The 32 px Display role is `Heading` with a font size override, as the heading of the spectator card. No surface of a run uses the DOS font any more |
| Theme | `Theme` of `FoundationInventoryArt`, built by [StyleTheme.cs](../../../src/godot-game/game/foundation/style/StyleTheme.cs). The view that makes the art object also frees it. `InspectionTheme.tres` belongs to the start menu, the in-run menu and the inspection hub; no campaign surface loads it |
| Colours | [StylePalette.cs](../../../src/godot-game/game/foundation/style/StylePalette.cs). Only the terrain, the players and the sky have colours of their own |

There is no `components.json`, Tailwind or PostCSS configuration. The shadcn gate and the component inventory do not apply.

Reuse these delivered helpers. The list is a guide, not a limit: `Surface` (it draws the rusted steel), `Heading`, `LabelAt`, `ButtonAt`, `Caption`, `BoundedHeading`, `Flow` and `Bounds` in [FoundationCampLayout.cs](../../../src/godot-game/game/foundation/camp/FoundationCampLayout.cs), `AddBackdrop`, `AddTape` and `Notice` in [StyleDecor.cs](../../../src/godot-game/game/foundation/style/StyleDecor.cs), and the camp and HUD notice slot. `Heading` needs a label that is already in the tree. The inspection hub's map and outcome samples show the idea only; do not reuse or change those classes.

## Spacing Scale

Unchanged. Every value is a multiple of 4.

| Token | Value | Phase 8 usage |
| --- | --- | --- |
| xs | 4px | Gap between action row and minimap, gap below the minimap, icon to text |
| sm | 8px | Prompt top and bottom padding, `Surface` backing inset, gap between rows of a group |
| md | 16px | Card padding, prompt column gutter, gap between two buttons |
| lg | 24px | One Body text line, defeat card padding |
| xl | 32px | Player lane, legend row, rally action line |
| 2xl | 48px | Map header row, card and defeat buttons |
| 3xl | 64px | Sun diameter, smallest height of the terrain band |

Exceptions:

- The minimap strip ends 4 px above the screen edge, not 24 px (UA-1). In play this is the only free place that shows the whole axis.
- Buttons have the margins of the theme: 14 px at each side, 6 px above and below.
- **Close map** uses the 40 px header slot of the frame at y 4 and is about 100 px wide.
- Marker sizes come from the art: portal 15×12, camp 13×11, moon 42×42. They are drawn at ×1 or ×2 without smoothing.

## Typography

| Role | Size | Weight | Line height | Phase 8 usage |
| --- | --- | --- | --- | --- |
| Body | 16px | 400 | 1.5 | Clock, hint, prompt text, map names and legend, card text, player digits (700) |
| Button | 16px | 400 | theme | Every button |
| Label | 20px | 400 | 1.5 | Rally title (`ControlLabel` of the theme) |
| Heading | 24px | 700 | 1.2 | Map title, victory title (`Heading`) |
| Display | 32px | 700 | 1.2 | Defeat title (`Heading` with a size override) |

Sizes: 16, 20, 24 and 32. Weights: 400 and 700. No text is smaller than 16 px. Numbers show in full with invariant digits.

## Color

The palette is that of the screens inside a run (U-49). Code uses the names of `StylePalette`; the values here are for the reader. The 60/30/10 split applies to interface surfaces, not to the world, the map or the sky.

| Role | Name | Value | Usage |
| --- | --- | --- | --- |
| Dominant (60%) | `Panel` | `#191613` | Map, prompt, victory and defeat surfaces, clock and token plates |
| Secondary (30%) | `Button` | `#241E19` | Usable rally action line, map player lanes, button fills of the theme |
| Accent (10%) | `Accent` | `#D8792B` | Reserved list below |
| Destructive | `Bad` | `#B03A2A` | Not used in this phase |

| Supporting role | Name | Value | Usage |
| --- | --- | --- | --- |
| Text and essential markers | `Text` | `#E6DCC8` | All text, camp border, walls, towers, position ticks, own-token outline. "Cream" below means this colour |
| Disabled fill | `EmptySlot` | `#110F0D` | Action line when E does nothing |
| Warning emphasis | `WarningTint` | `#FFB39E` | Clock text and its "!" in the last 30 s of daylight, reason in the rally prompt |
| Cover of the defeat screen | `BackdropCentre`, `BackdropEdge` | `#100D0B` at 85 %, `#0A0807` at 97 % | `StyleDecor.AddBackdrop` |

| Colour outside the palette | Value | Usage |
| --- | --- | --- |
| Map unexplored / explored | `#151C20` / `#59714C` | Terrain on both maps |
| Players 1–4 | `#F0C46A` square, `#74BDE0` triangle, `#DB91B8` diamond, `#A3CC83` cross | Map tokens, always with a number |
| Sun disc / rim | `#FFF3C4` / `#4A3218` | Sky only |

Accent reserved for:

1. The 2 px keyboard focus ring of the theme.
2. The 4 px left edge of the rally action line, only while E sends a command.
3. The first button of the victory card and of the defeat screen may use `AccentButton` with its dark text, as the spectator card does for **Respawn**.

The yellow of player 1 is an identity colour and no accent.

Contrast, calculated from the values above:

| Pair | Ratio | Need |
| --- | --- | --- |
| Text on `Panel` / on `Button` / on `EmptySlot` | 13.24 / 12.11 / 14.06 | 4.5 |
| Warning emphasis on `Panel` / on `EmptySlot` | 10.46 / 11.11 | 4.5 |
| Name of the dark **Ready arrows** tile while no bow is held, over dark / bright scenery | 4.14 / 3.50 | 3.0, disabled text |
| Dark text on an accent button | 6.00 | 4.5 |
| Accent edge on `Panel` / on `Button` | 5.74 / 5.25 | 3.0 |
| Cream markers on explored / unexplored | 3.97 / 12.66 | 3.0 |
| Cream line around camp, portal and ruin against their dark body `#50493D` | 6.54 | 3.0 |
| Explored against unexplored | 3.19 | 3.0 |
| Player colours on `Panel` | 7.51 to 10.99 | 3.0 |
| Sun rim on day / dawn sky | 4.67 / 3.65 | 3.0 |

No text stands directly on the terrain; markers there are graphics and need 3.0. The body of the camp, portal and ruin pictures reaches only 1.65 on explored ground, so each picture has a cream line around it (U-114). Player colours do not reach enough contrast on explored ground (yellow 3.29, others less). For that reason every token sits on a dark plate. Colour is never the only signal: players have a shape and a number, a ruin has its own picture, a night warning has "!" and words, a blocked action has a reason and no "E:".

## Copywriting Contract

Style: short, plain sentences. Money reads `{n} money`. Sides use the delivered words `camp.side.left` and `camp.side.right`, in the delivered pattern "Tower 1 (left)". Portal numbers count outward from the camp, on each side.

Every string below is a row in [en.json](../../../src/godot-game/game/content/text/en.json), except the two marked "in code". New keys start with `campaign.`. Add every ID to `FoundationCampCopy.RequiredIds`. New placeholders for `TYPES` in the text tool: `stage`, `stationed`, `needed`, `melee`, `unarmed` as integers and `portal` as text.

**Plural forms need a change in the text tool.** `catalogRows` in `text-data.cjs` writes forms only for IDs that start with `count.` or `camp.`, and `camp.` rows get the same text three times. It must also write the forms for `campaign.` rows with `{count}`, from the zero and one texts below. `CampCopyReader` refuses a form that leaves out a placeholder of its row, so every form keeps all of them. A text without the number is a row of its own.

### Actions and main states

| Element | Copy |
| --- | --- |
| Primary action, rally | **E: Send squad · {price} money** |
| Primary action, victory | **Continue** |
| Primary action, defeat | **New run** (solo, host), **Main menu** (guest) |
| Primary action, map | **M** opens, **Close map** closes |
| Empty state | Map with nothing explored: a dark strip with the legend and "Only explored places are shown. Zombies never appear on the map." Rally with no target: "Send squad · {price} money" with "No known portal on this side." beside it |
| Loading state | **Loading the map…** |
| Error state | **Map unavailable. Close it and press M to try again.** Rally rejection: **Squad not sent: {reason}. No money was spent.** |
| Destructive confirmation | This phase adds none. Send is a priced direct action, like every purchase of Phase 7. Recall is free. Main menu on the victory card opens the leave question of the in-run menu (UA-13) |

### Clock, hint and HUD

| Key | Text | Note |
| --- | --- | --- |
| `camp.clock.day` | Day {day} · Daylight · Stage {stage} | Changed: no countdown (U-02) |
| `camp.clock.night` | Day {day} · Night · Stage {stage} | Changed |
| `campaign.clock.night-close` | Day {day} · Night is close · Stage {stage} | New, last 30 s of daylight |
| `campaign.hud.close-map-first` | Close the map first (M). | Tooltip and description of the disabled **Open inventory** |
| in code | Move: A / D or arrows. M: Map. Esc: Menu. | One line for every role. Replaces the delivered line (UA-7). The movement is the first line and "M: Map. Esc: Menu." the second. This line break is fixed, because an exported game has no data that tells where a text may break. With changed buttons a line can get too long; then it breaks once more, also between a button and its action |

### Map

| Key | Text |
| --- | --- |
| `campaign.map.title` | Camp map |
| `campaign.map.close` | Close map |
| `campaign.map.loading` | Loading the map… |
| `campaign.map.unavailable` | Map unavailable. Close it and press M to try again. |
| `campaign.map.note` | Only explored places are shown. Zombies never appear on the map. |
| `campaign.map.you` / `campaign.map.player` | P{slot} · You / P{slot} · {name} |
| `campaign.map.legend.you` / `.teammate` / `.camp` | You / Teammate / Camp |
| `campaign.map.legend.portal` / `.ruin` | Portal / Destroyed portal |
| `campaign.map.legend.wall` / `.tower` | Wall / Tower |
| `campaign.map.legend.border` / `.unexplored` | Camp border / Unexplored |
| `campaign.portal.name` | Portal {number} ({side}) |

### Rally

| Key | Text | Forms and notes |
| --- | --- | --- |
| `campaign.rally.name` | Rally point ({side}) | |
| `campaign.rally.next` | Next: {portal} | |
| `campaign.rally.next-none` | Next: no known portal | |
| `campaign.rally.target` | Target: {portal} | |
| `campaign.rally.counts` | Stationed {stationed} · Ready {count} | same text in all forms |
| `campaign.rally.squad` | Squad: {melee} melee · {count} archers | one: "Squad: {melee} melee · {count} archer" (U-108) |
| `campaign.rally.squad-unarmed` | Squad: {melee} melee · {count} archers · {unarmed} unarmed | one: "Squad: {melee} melee · {count} archer · {unarmed} unarmed" (U-108) |
| `campaign.rally.out` | Squad out: {count} warriors | one: "Squad out: {count} warrior" |
| `campaign.rally.send` | E: Send squad · {price} money | Send can be used |
| `campaign.rally.send-blocked` | Send squad · {price} money | Send cannot be used; the reason stands beside it |
| `campaign.rally.recall` | E: Recall squad · free | Recall can be used |
| `campaign.rally.recall-wait` | Recall squad · free | First second after the offer changed |
| `campaign.rally.returning` | Returning · {count} warriors on the way | one: "Returning · {count} warrior on the way" |
| `campaign.rally.sending` / `.recalling` | Sending squad… / Recalling squad… | |
| `campaign.rally.sent` | Squad sent to {portal}. | |
| `campaign.rally.recalled` | Squad recalled. {count} warriors are returning. | one: "Squad recalled. {count} warrior is returning." |
| `campaign.rally.blocked.ready` | Only {count} of {needed} warriors are ready. | one: "Only {count} of {needed} warriors is ready." |
| `campaign.rally.blocked.none` | No warriors are ready. A squad needs {needed}. | Used at zero; no plural forms |
| `campaign.rally.blocked.target` | No known portal on this side. | |
| `campaign.rally.blocked.out` | A squad is already out on this side. | |
| `campaign.rally.blocked.returning` | The last squad is still returning. | |
| `campaign.rally.blocked.changed` | The offer changed. | The action line below shows the new one |
| `campaign.rally.blocked.reach` | You are out of reach. | |
| `campaign.rally.blocked.unavailable` | The rally point is unavailable. | Any other status |
| `campaign.rally.send-failed` | Squad not sent: {reason}. No money was spent. | Shorter than `camp.error.not-completed`, so it stays on one line |
| `campaign.rally.recall-failed` | Squad not recalled: {reason}. | Never mentions money |
| `campaign.rally.recall-late` | The squad is already returning. | Also when that squad no longer exists |
| `camp.money.need` (exists) | Need {price} carried money; you carry {money}. | |

Forms that are not listed equal the text. As in Phase 7, the full stop of a reason is dropped when it fills `{reason}`.

### Outcomes and activities

| Key | Text |
| --- | --- |
| `campaign.victory.title` | Victory |
| `campaign.victory.day` | All portals destroyed on day {day}. |
| `outcome.victory` (exists) | Victory recorded. Living zombies can still threaten the camp. |
| `campaign.victory.host-note` | Main menu ends the session for every player. |
| `campaign.victory.guest-note` | Only the host can continue. You can keep playing. |
| `outcome.continue`, `outcome.main-menu`, `outcome.new` (exist) | Continue, Main menu, New run |
| `campaign.defeat.title` | The camp has fallen |
| `campaign.defeat.day` | Day {day} |
| `campaign.defeat.main` | The main building was destroyed. |
| `campaign.defeat.survivors` | No living survivors are left. |
| `campaign.defeat.earlier-victory` | Victory on day {day} stays recorded. |
| `campaign.defeat.next` | Start a new run or return to the main menu. |
| `campaign.defeat.host-note` | Both choices end this session for every player. |
| `campaign.defeat.guest-note` | Only the host can start a new run. |
| `campaign.defeat.host-left` | The camp fell on day {day}. The host ended the session. |
| `camp.activity.assaulting` | Out with the squad |
| `camp.activity.assault-returning` | Returning from the assault |

Warriors at a wall or at the main refuge keep the delivered "Guarding {post}".

`outcome.defeat` offers "Load a save". This phase does not use it on the live screen and leaves it unchanged for Phase 9 (UA-14). The delivered `warning.*` rows about retaliation-like events stay unused.

### Longer text

- A single line has room for text 40 % longer without clipping. Text that does not fit wraps, and its box grows.
- The expanded catalog replaces every text with one more than twice as long. With it, nothing may clip or overlap, and every action stays reachable. The sections below say how each part grows.
- Only player names may be cut with an ellipsis. The People tab shows the full name.

## Layout and Interaction

### Screen bands at 1280×720

| Element | Rectangle (x, y, width, height) | Order | Status |
| --- | --- | --- | --- |
| Health, stamina, rest, money, load, speed | inside (24, 24, 604, 86) | HUD, z 15 | delivered |
| Clock plate | (636, 8, 290, 24) | HUD | delivered, new text |
| World hint | (636, 36, 290, 97) | HUD | delivered, new text |
| LAN roster | (936, 4, 320, up to about 166) | HUD | delivered |
| Camp and HUD notice | (24, 76, 580, 36) | z 52 | delivered |
| Control-transfer notice | (424, 141, 432, 42), 8 px below the hint; it follows a taller hint | z 53 | delivered (#40) |
| Full screens: inventory, camp window | full view with a dark backdrop; top row with tabs and **Close** y 16–50, panels (24, 68, 1232, 576), bottom row y 652–702 | z 50 | delivered (#38) |
| HUD while a full screen is open | health, stamina and load in the top row; clock (966, 662, 290, 24) in the bottom row | z 51 | delivered (#38) |
| Construction site panel | (808, 112, 448, 528) | z 50 | delivered |
| **Expanded map** | (24, 112, 1232, 528) | z 50 | new |
| **Victory card** | (424, 160, 432, 192), LAN 216 high; spectator (512, 160, 416, same height) | z 56 | new |
| **Rally prompt** | (320, 140, 640, 96); with a message (320, 140, 640, 120) (changed 2026-12-28, [specification 17.13](../../../specs/0.1/initial-spec.md#1713-ground-of-several-kinds-and-a-lower-ground-line-2026-12-28-quick-261228-g7t)) | z 12, under the cues of the camp (z 13) | new |
| Action row | (24, 648, 1232, 48) | HUD | delivered |
| **Minimap strip** | (24, 700, 1232, 16) | HUD | new |
| In-run menu | full view | z 57 | delivered (#36) |
| Damage tint | 14 px screen edges | z 58 | delivered |
| **Defeat screen** | full view, card (344, 204, 592, up to 312) | z 59 | new |

A window that is not 16:9 has a wider or a higher view. The new elements follow it (U-89); at 16:9 they stand exactly at the places above:

- The minimap strip, the rally prompt and the content of the map stay in the middle. The strip stays 4 px above the lower edge, so it keeps its distance to the action row. The prompt keeps its distance to the upper edge.
- The victory card stays in the middle and keeps its distance to the upper edge. For a spectator it never starts left of x 512, so it stays clear of the spectator card.
- The defeat screen stays in the middle in both directions.

While a full screen is open, the action row, the money, the load text, the load effects and the movement notice of the HUD are hidden, and the hint and the roster are transparent. The minimap strip is hidden too (U-49). The map and the construction site panel change nothing at the HUD.

Calculated separation:

| New element | Nearest neighbours | Result |
| --- | --- | --- |
| Minimap y 700–716 | Action row ends y 696, spectator card ends y 696, map and site panel end y 640 | 4 px clear. The damage tint covers y 706–720 for 250 ms. Under a full screen the strip is hidden, because its first 2 px would meet the bottom row |
| Prompt y 140–236, x 320–960 | Hint ends y 133, characters stand at y 544–624, action row starts y 648 | 7 px below the hint, in the sky above the characters. Hidden while a panel is open |
| Prompt with a message, y 140–260 | The same | Grows downward and stays above the characters |
| Prompt and victory card, both from about y 140 to 160 on | They would share the middle of the view | Never together. While the card shows, the prompt is hidden and its key sends nothing, as behind a panel or the map. After Continue the prompt is back |
| Prompt and notice slot, x 320–604 | A notice of one or two lines ends y 136 | Clear. Below a longer notice the prompt begins 4 px lower than the notice ends, as below the transfer notice |
| Prompt and camp cues (work bars, waiting and interruption markers, people inside; box y 136–640) | A cue of a high building beside the rally can lie in the place of the prompt | The cue is drawn over the prompt (z 13 over z 12). Both lie under the aim of a bow (z 14), the HUD (z 15), the spectator card, panels, notices and cards |
| Victory card y 160–376, x 424–856 | Hint ends y 133, tabs and **Close** of a full screen end y 50, header of the map and of the site panel ends y 160, roster starts x 936, name labels start y 472 | Clear of these, so of the tabs, **Close camp**, **Close site**, **Close inventory** and **Close map**. Exceptions: the transfer notice, raised name labels and bag windows, below |
| Victory card for a spectator, x 512–928, y 160–376 | Spectator card ends about x 489 and starts about y 342; roster starts x 936 | About 23 px and 8 px clear at the sides, for any height |
| Map | Same height as the site panel; only one panel is open at a time | No overlap with HUD, roster below y 112 excepted |
| Notice slot y 76–112, x 24–604 | Panels of a full screen start y 68 | It lies over their top and their headings for its short time. Delivered |

The roster is the one delivered risk. With four players its last row may reach about y 170 and lie under the header row of the site panel. This exists today; the map inherits it. Under a full screen the roster is transparent.

Three things can meet the victory card:

- **The transfer notice** shows for 2 s after a respawn, y 141–183. Meanwhile the card starts 8 px below it and then goes back to its place.
- **Name labels.** Players less than 6 u apart get their labels raised by 28 px each. Even the third raised label (y 388) is clear of the LAN card, which ends at y 376. The players themselves stay free, and the maps show them.
- **Bag windows** of the inventory. The player can place them anywhere in the panel area, y 68–644, and then their title row or close button may be covered. Escape still closes the last opened window, and closing the card frees the place. A guest cannot close the card, so a guest uses Escape.

Godot sends the mouse to the control that comes last in the tree, whatever its z is. The victory card and the defeat screen must therefore be later children than every panel. The in-run menu moves itself to the front in every frame while it is open, so it stays above the card.

### Visual anchors

| Surface | Seen first | Then |
| --- | --- | --- |
| Play | The world | Clock, then the prompt when a rally is near |
| Map | Own token with its cream outline | Known portals, then the camp borders |
| Rally prompt | Action line with its accent edge or its reason | Next portal and counts |
| Victory card | "Victory" | Warning, then **Continue** |
| Defeat | "The camp has fallen" | Causes, then **New run** |

### Shared map model

One pure model makes the marker list for the strip and the expanded map. Both show the full axis from −320 u to +320 u with the same scale: `x = 640 + 1.9 × u` on the screen. The camp is always at x 640. The six portals are at x 108, 279, 450, 830, 1001 and 1172.

Draw order, first to last:

| Layer | Look | Shown when |
| --- | --- | --- |
| Terrain | `#151C20`; explored spans `#59714C` | always |
| Camp borders | 2 px cream line, full height | always |
| Camp | `camp-map` with a cream line around it | always |
| Tower | cream triangle | complete, not destroyed, on explored ground |
| Wall | cream bar | complete, not destroyed, on explored ground |
| Portal | `portal-map`, or `portal-map-ruin` after destruction, with a cream line around it | on explored ground |
| Player | shape in player colour with the slot number, on a dark plate | the player controls a living survivor |

Never shown, on either map and for no role: zombies, waves, defenders, portals or sites on unexplored ground, animals, corpses, loot, camp survivors, squad positions, and unfinished or destroyed defenses. There is no "?" or empty slot for an unknown portal, because that would tell that one exists. The map model receives only filtered data, so logs and drivers cannot leak it either.

An explored place stays explored when players leave or switch survivors. Watching a teammate reveals nothing.

### Minimap strip (UA-1, UA-2)

- Rectangle (24, 700, 1232, 16). No title, no legend, no tooltip. It ignores the mouse and never takes focus.
- Markers have their original size. The line around the camp, a portal and a ruin is one authored pixel thick: 1 px on the strip and 2 px on the expanded map and in its legend. It follows the picture and does not fill it. A portal with its line is 17×14 on the strip and stays inside its 16 px. Wall 4×12, tower 6 wide and 8 high. A tower stands 4 u behind its wall, which is 7.6 px, so 2.6 px stay free between them. The outer wall stands on the border line and is drawn over it.
- A player token is 24×16: a 12 px shape, then a 16 px bold digit, on a dark plate. The own token has a 1 px cream outline and is drawn last.
- Tokens closer than 24 px move apart in slot order, centred on their mean position and kept inside the strip. A 2 px cream tick stays at each true position. Four tokens together are 96 px wide and may cover the camp; the expanded map shows them apart.
- The strip belongs to the HUD. It shows in play, for spectators, and with the site panel, the expanded map and the victory card. It is hidden while the inventory or the camp window is open, and on the defeat screen (U-49). Before the first state it shows only unexplored ground.

### Expanded map (UA-3, UA-4, UA-5)

Frame: a `Surface` at (24, 112, 1232, 528), with the HUD and the strip around it. It is no full screen (U-49). Its backing is opaque: the bright label of the own player and the figures shone through at 0.88. Positions below are inside this frame. The map x is `616 + 1.9 × u`.

| Part | y | Content |
| --- | --- | --- |
| Header | 4–46 | "Camp map" at x 16; **Close map** ends 8 px from the right edge, about 100 px wide |
| Portal names | 56–80 | Name of each known portal, centred on it, in a 152 px column |
| Terrain band | 88–216 | Same layers, markers higher but not much wider: portal 30×24 and camp 26×22 without their 2 px line, wall 4×24, tower 8×16. The horizontal scale is the same as on the strip, so wall and tower are still 7.6 px apart and keep 1.6 px free |
| Player lanes | 224–352 | One 32 px lane per player with a living survivor, in slot order: token at the true x, then "P2 · Name", and a 2 px line up to the band. No spreading is needed |
| Legend | 16 px below the lanes, at most 368–432 | 9 entries in 5 columns of 224 px, 16 px apart, and 2 rows of 32 px, each with its picture |
| Note | 8 px below the legend, at most 440–464 | `campaign.map.note`, or the loading or error text |

- A name in a lane is at most 240 px wide, then an ellipsis. It stands right of the token, or left of it when it would leave the frame.
- With longer text the portal names and legend wrap and push the rest down. The terrain band gives up height first, down to 64 px. If that is not enough, the part below the header scrolls with the wheel. The header never moves.
- The map updates live. A destroyed portal changes its picture without any notice.

Input:

| Situation | Rule |
| --- | --- |
| M in play | Opens the map |
| M, Escape or **Close map** | Closes the map. Escape does nothing else in that press |
| E, I, 1–4, movement, jump, attack | Consumed. The world, zombies and other players go on |
| M while inventory, camp window, site panel or in-run menu is open | Nothing. One panel at a time |
| M while the bag opens (0.55 s) | Ends the opening and opens the map. The inventory does not follow |
| M in a text field | Goes to the field |
| **Open inventory** in the action row | Disabled, with "Close the map first (M)." |
| Held keys at open and close | Cleared. A key works again after a new press |
| Click on the map | Stays in the map; nothing is selectable |
| Window loses focus | The map stays open; held keys are cleared |
| Death, a new controlled survivor, loss of connection, defeat | The map closes without a message |
| Spectator | May open the map. The spectator card is hidden while it is open and comes back unchanged |

Focus: **Close map** gets focus on opening and is the only stop, so Tab stays on it. Enter and Space press it. Closing releases the focus, because a focused control blocks movement.

### Clock and world hint (UA-6, UA-7)

- The plate, the "!" place and the 24 px text offset stay as delivered. The longest text, "Day 1000 · Night is close · Stage 10", is 257 px and the text field is 262 px.
- Daylight and night use cream text without "!". In the last 30 s of daylight the plate shows "!" and `campaign.clock.night-close` in `#FFB39E`. No number, bar or blinking.
- The stage is the number of the campaign data: 0 to 4 today, higher when the data has more stages.
- A longer text wraps. The plate grows by 24 px per line, and the hint moves down by the same amount. The transfer notice follows the hint.
- Under a full screen the clock stands in the bottom row, one line at y 662. A plate with more lines moves up only as far as it must to end 2 px above the screen edge: two lines start at y 662, three at y 646, below the panels (recommendation of plan 08-27; section 17.6 names no rule).
- Spectators see the clock. The defeat screen shows its own day.
- The hint keeps its four lines. The new controls line plus the longest delivered second line measures four lines in every role.
- When a rally is the E target, the hint names no site. The prompt says what E does.
- The hint keeps "Esc: Menu." while only the victory card is open, because Escape opens the in-run menu then.

### Sky and backdrop (UA-8)

All of it is drawn as children of the `Sky` control, behind the world, in this order: sky colour, sun and moon, clouds, hills, middle forest, near forest (changed by U-110: the clouds were behind the sun and the moon).

- Progress: `p = (Elapsed − PhaseStartedAt) / (PhaseEndsAt − PhaseStartedAt)`, limited to 0–1. It uses the lengths of the state, not 600 s and 300 s.
- The body's centre is at `x = 1280 × p`, `y = 440 − 240 × sin(π × p)`. It rises at the left edge, is highest at y 200 and sets at the right edge.
- Daylight shows only the sun. Night shows only the moon. They never show together.
- Sun: a 64 px disc with a 2 px rim, drawn in code because no sun picture exists. Moon: the 42 px picture at ×2.
- Sun and moon do not move with the camera. Clouds do not drift. Hills, middle forest and near forest move with the authored factors 0.12, 0.35 and 0.7 and reach past both map ends without a gap.
- Colour: the place in the cycle is `p × 2/3` by day and `2/3 + p × 1/3` by night. Colours blend between the five authored light keys.
- The tint applies to the world and the backdrop. HUD, prompt, maps and cards keep full brightness. Name labels, target markers, work cues and the acid of spitters and bloaters in the world also keep it (U-109).
- Without clock data the day look shows.
- No text, bar or number belongs to the sky.

### Rally banner and prompt (UA-9, UA-10, UA-11)

**Banner.** `banner-pole` with the `banner-0` to `banner-5` loop stands on the ground at the published rally position. It moves at once when the border moves. It looks the same on both sides and in every order state. It stands in front of the plants and the structures and behind every character, the archer on the tower beside it included.

**Which target E uses.**

1. The main building.
2. The nearest of rally and building site. At equal distance the smaller ID wins.
3. The single nearby target.

Only the winner shows a prompt or hint. A tower stands 1 u from the rally, so one step changes the winner. The prompt and the command always carry the same rally ID, portal and price.

**Panel.** A `Surface` at (320, 140, 640, 96), or 120 px high while it shows a message. A hint of more lines, a transfer notice, a notice of three or more lines in the slot or a waiting row of the roster moves it down: it begins 4 px below the lowest of them. It ignores the mouse, has no buttons and takes no focus.

| Row | Left column (16, 296 wide) | Right column (328, 296 wide) |
| --- | --- | --- |
| y 8, 24 high | `campaign.rally.name`, 20 px | Next portal; during an assault the target; nothing while a squad comes back (U-108) |
| y 32, 24 high | Stationed and ready | Planned squad; during an assault the warriors out; nothing while a squad comes back, because the action line has the number on the way (U-108) |
| Message, 24 high | Only when there is one: result of the last command, across both columns, 592 wide | |
| Last row, 32 high | Action line across both columns, 608 wide, text inset 8 | |

- "Stationed" counts the warriors of this side who are at home. A member of a returning squad counts from the moment he is inside the border and not in a fight, so stationed, out and on the way are always the whole side (U-111). "Ready" counts those who could join now, including unarmed ones. A member of a squad is not ready before his order ends.
- The planned squad shows the warriors who would go now, at most the squad size. With nobody ready it reads "0 melee · 0 archers". The unarmed part appears only when it is above zero.
- Longer text wraps. The panel then grows downward; its upper edge stays.
- The prompt is shown while the rally is the E target and gameplay owns input. It is hidden while any panel, the map, the in-run menu, the victory card or the defeat screen is open, and for spectators. The rally still wins E then, so no other window opens in its place.

**Action line.** It shows the current offer, the price, and the reason when the offer cannot be used.

| State | Text | Look | E |
| --- | --- | --- | --- |
| Send ready | `campaign.rally.send` | `Button` fill, `Accent` edge | Sends once |
| No known target: all destroyed, or the next one unexplored | `campaign.rally.send-blocked`, then `campaign.rally.blocked.target` | Disabled fill, offer in cream, reason in warning colour | Nothing is sent |
| Too few ready | `campaign.rally.send-blocked`, then `.blocked.ready` or `.blocked.none` | Same | Nothing is sent |
| Too little carried money | `campaign.rally.send-blocked`, then `camp.money.need` | Same | Nothing is sent |
| Squad out | `campaign.rally.recall` | `Button` fill, `Accent` edge | Recalls once, free |
| Squad returning | `campaign.rally.returning` | Disabled fill, cream text | Nothing is sent |
| Request in flight | `campaign.rally.sending` / `.recalling` | Disabled fill, cream text | Nothing is sent |
| First second after the offer changed between Send and Recall | `campaign.rally.send-blocked` or `.recall-wait`, without a reason | Disabled fill, cream text | Nothing is sent |

"Disabled fill" is `EmptySlot`.

- The offer stands at the left. The reason follows after 16 px on the same line. The longest usual pair, "Send squad · 25 money" and "No warriors are ready. A squad needs 8.", needs 473 of 592 px.
- A longer reason wraps in the space beside the offer. If less than 200 px is left there, it goes below the offer.

**Message row.** It stands above the action line and never replaces the offer.

| Message | Text | Time |
| --- | --- | --- |
| Accepted | `campaign.rally.sent` / `.recalled`, cream | 2 s |
| Rejected | `campaign.rally.send-failed` / `.recall-failed`, warning colour | 6 s |

A new command or the end of the prompt removes the message earlier. So does the first world that no longer agrees with an accepted one: the sent squad is not out any more, or the recalled one is not on its way any more (U-108). Normal messages fit one line of 592 px (the longest is 578 px). Text 40 % longer may take two lines, the expanded catalog three. Each more line makes the panel 24 px higher.

**One press, one command.**

- A press sends exactly the command whose offer the line shows with "E:". It never does anything else, whatever arrives while it is on its way.
- Send carries the rally, the portal and the price that were shown. Recall carries the rally and the ID of the order that was shown. The host refuses a command that no longer fits: it never turns Send into Recall, and a late Recall never hits a newer squad.
- When the offer changes from Send to Recall, or from Recall or Returning back to Send, the new one can be used after 1 s. The second runs only while the prompt is on the screen, so it stands still behind the map, a panel or the victory card (U-86). So a press meant for Send cannot recall a squad that another player has paid for in that moment, and a double press after Send cannot recall the own squad.
- The pending text stays until the answer and a state that includes it have arrived.
- A held key, a repeat, or a press in flight sends nothing.

Other rules:

- One reason shows at a time, in this order: target, ready count, money. A squad that is out or returning shows its own state instead.
- The reason for a missing target never tells whether an unknown portal exists.
- The stash is not mentioned. Only the money the player carries counts.
- "Returning" stays until every living member can be allocated again, even when other warriors are ready. If nobody is left, the line goes straight to the normal state. It does so too when a recall comes while all members are still inside the border: the order ends at once and the money stays spent.
- **Access lost.** Walking away removes the prompt without a message. If a request was in flight and is rejected, the message appears in the notice slot (24, 76, 580, 36) for 2 s. The slot may grow to two lines, y 76–136, and up to five lines with the expanded test texts, y 76–199. An accepted request needs no notice; the prompt shows it on return.
- If the border moves, the prompt follows the new position and closes when it is out of reach.
- If two players press at once, one order is accepted. The other player reads "Squad not sent: A squad is already out on this side. No money was spent." above the Recall offer.

The People tab shows squad members as "Out with the squad" or "Returning from the assault". No other place announces a squad.

### Portals in the world (UA-16)

| State | Rule | Look |
| --- | --- | --- |
| Intact | Health above 75 % | Back, front and the idle loop |
| Damaged | 75 % or less | First debris set (6 stones); loop at 75 % brightness |
| Badly damaged | 40 % or less | Both debris sets (13 stones); loop at 50 % brightness with a flicker |
| Destroying | First 7.571 s after destruction | Frame of the destruction clip by age, with both debris sets. Back and front fade out over the first 1.0 s (changed by U-107) |
| Ruin | Later, for ever | Permanent ruin, with both debris sets at its foot (changed by U-107) |

- The lowest visible row of every stone, of the clip and of the ruin stands on the ground line. A stone may lie one authored pixel deeper. The stones are spread over the whole foot, stay behind characters and block nobody (changed by U-107). A ruin and its stones lie behind animals, carcasses and plants, so nothing that a player can use is hidden for ever.
- The loop of a living portal ends on the lowest visible row of its rocks.

- A living portal that loses health brightens for 150 ms. Flicker and flash stay at or below three per second.
- There is no health bar and no health number.
- People can pass as soon as the portal is destroyed, while the clip still plays.
- The map picture changes at the same time. Nothing else tells anyone.

### Victory card (UA-12, UA-13)

A `Surface` at (424, 160, 432, 192), with 16 px padding and 400 px of text width. In LAN it is 24 px higher for the note. For a spectator it is (512, 160, 416, same height), right of the spectator card; the text is then 384 px wide and two buttons are 184 px wide.

| Part | Height |
| --- | --- |
| "Victory", 24 px bold | 32 |
| `campaign.victory.day` | 24 |
| `outcome.victory` | 48 (two lines) |
| LAN note, host or guest text | 24, not in solo |
| Gap | 8 |
| Buttons, 192×48 each, 16 px apart | 48 |

| Role | Buttons | Continue |
| --- | --- | --- |
| Solo | Continue, Main menu | Closes the card; play goes on |
| Host | Continue, Main menu | Closes the card for everyone. Works while the host is a spectator |
| Guest | Main menu | No button. The note says why. The card leaves when the host continues |

- The card appears with the state that contains the victory and stays until the host's dismissal is in the state. A restore shows the same.
- It never owns the keyboard. Movement, attack, E, M, I and 1–4 work as if it were not there, except that E at a rally sends nothing until the card is closed. The buttons have no focus mode and Tab does not reach them. Play needs the mouse anyway.
- **Click-through.** The card takes every click on its surface. A button acts only when press and release are both on it. A press that starts on the card never attacks or draws a bow. A press that starts outside belongs to the world until its release.
- **Dragging from a panel.** A release over the card cancels the drag, and the item stays where it was. While the pointer is over the card, no cell or slot is marked as a target. A bag window that is being moved stays at its last place. This needs an explicit check, because the inventory reads the release before the card does and would drop into the covered cell.
- While the pointer is over the card, the aim cross is hidden and the normal pointer shows, also with a bow.
- **Above a panel.** The open panel stays open and keeps its input and focus. The card covers part of its content but not its tabs or the panel's own Close button, also over a full screen, where the card lies on the middle of the panels. A bag window can lie under it (see the bands above). On the map it covers the centre, so a guest may see the camp only on the strip, which stays visible with the map, until the host continues.
- **Escape.** With a panel or the map open, Escape belongs to that panel. With only the card open, Escape opens the in-run menu. The card stays under it and is there again when the menu closes. Escape never closes the card and never leaves the run by itself.
- **Main menu.** Solo ends the run. Host ends the session. Guest leaves alone. The button opens the leave question of the in-run menu. "Keep playing" and Escape there go back to the card, not to the first page of the menu.
- With longer text the card grows downward and may widen to 560 px, centred on the middle of the view (x 640 at 16:9). For a spectator it keeps its left edge at x 512 at 16:9, widens to the right, and starts 8 px below the roster when it gets under it. Buttons that no longer fit side by side stack.
- If the hint is taller than normal, the card starts 8 px below it. While the transfer notice shows, the card starts 8 px below the notice.

### Defeat screen (UA-14, UA-15)

A dark cover over the whole view (`StyleDecor.AddBackdrop`, the same as under a full screen) and a centred `Surface`, 592 px wide with 24 px padding. It also covers an open full screen.

Order from the top: title (40), gap 8, day (24), one line per cause (24 each), gap 8, earlier victory if there was one (24), next step (24), LAN note (24), gap 16, buttons (48). The tallest normal case is 312 px, y 204–516.

| Role | Texts | Buttons |
| --- | --- | --- |
| Solo | `campaign.defeat.next` | **New run**, **Main menu** |
| Host | `campaign.defeat.next`, host note | **New run**, **Main menu** |
| Guest | Guest note | **Main menu** |

- Both causes show when both are true in the same resolved moment, main building first.
- The day is the day of the defeat. A victory in the same moment is never mentioned, because it was not awarded.
- The screen closes the inventory, camp window, site panel, map, in-run menu, victory card, prompt and spectator card. "Waiting for a survivor" never shows after a defeat.
- The in-run menu closes also when it shows its sound page or its leave question (U-34). It cannot be opened again; the buttons of the screen are the only way on. **Main menu** on the defeat screen asks nothing.
- It takes all input. Escape, E, I, M and 1–4 do nothing. The last state stays behind it and no later message brings play back.
- Buttons accept input 500 ms after the screen appears, and only from a new press. Attack clicks or a held Enter cannot press them. They are drawn disabled until then.
- Focus starts on the first button after the 500 ms. Tab, arrow keys and Shift+Tab move between the buttons and wrap. Enter and Space press.
- The inner width is 592 − 2 × 24 = 544 px. Two buttons are 264×48 each with 16 px between them. One button is 544 px wide.
- **New run** leaves the finished run and starts a new one in the same mode. A new host session needs the guests to join again.
- If the host leaves first, the guest's menu shows `campaign.defeat.host-left` in its message line.
- A player who tries to join a run that is lost reads "The camp has fallen. Only the host can start a new run." in the menu, and not that the session is full. It is a menu text in code, made of the words of `campaign.defeat.title` and `campaign.defeat.guest-note`.
- Longer text wraps, buttons stack, and the card stays centred. The expanded catalog needs about 540 px of height.

### Order of input owners

| Open | Escape | M | E, I, 1–4, movement, attack |
| --- | --- | --- | --- |
| Nothing | Opens the in-run menu | Opens the map | Play |
| Victory card only | Opens the in-run menu | Opens the map | Play, outside the card; E at a rally does nothing |
| Map, with or without the card | Closes the map | Closes the map | Consumed |
| Panel, with or without the card | That panel's step | Consumed | That panel's rules |
| In-run menu, with or without the card | Its own step | Consumed | Consumed |
| Defeat | Nothing | Nothing | Nothing |

### Spectators

| Element | Rule |
| --- | --- |
| Clock, minimap, sky | Shown and live. A spectator has no full screen, so nothing hides the strip |
| Expanded map | M opens it; same content as for everyone |
| Rally prompt, E actions | None. No spectator request is ever sent |
| Victory card | Shown right of the spectator card; host may continue; Main menu follows the role |
| Defeat | Same screen as for the role |
| Camera | Delivered follow rules. It reveals nothing |

### Values the host sends

These values are not in today's public world. The host sends them, and a guest never takes them from its own configuration. Names are proposals; the wire plan fixes them.

| Value | Type | Used by |
| --- | --- | --- |
| Clock: stage | integer | `{stage}` in `camp.clock.day`, `camp.clock.night`, `campaign.clock.night-close` |
| Explored ground | list of from–to positions | Terrain and the filter of both maps |
| Portal, only on explored ground: health, maximum | numbers | Portal looks |
| Portal, only on explored ground: time of destruction or none | milliseconds | Destruction clip, ruin, map picture. Replaces today's `Active` |
| Portal: side and number | side, integer; may come from the ID | `campaign.portal.name` |
| Rally, one per side: ID, side, position | ID, side, position | Banner, reach, `campaign.rally.name` |
| Rally: stationed, ready | integers | `campaign.rally.counts`; ready also as `{count}` in `campaign.rally.blocked.ready` |
| Rally: squad size | integer | `{needed}` in `campaign.rally.blocked.ready` and `.none` |
| Rally: planned melee, archers, unarmed | integers | `campaign.rally.squad`, `.squad-unarmed` |
| Rally: next known portal or none | portal ID | `campaign.rally.next`, `.next-none`; terms of Send |
| Rally: order state (none, out, returning) | name | Choice of the action line |
| Rally: order ID | ID | Terms of Recall |
| Rally: target of the order | portal ID | `campaign.rally.target` |
| Rally: living members while the squad is out | integer | `campaign.rally.out` |
| Rally: living members still returning | integer | `campaign.rally.returning`, `.recalled` |
| Private offer of the rally in reach: Send price, also when Send is blocked | integer | `campaign.rally.send`, `.send-blocked`, `camp.money.need` |
| Private offer: status, with new values for too few ready, no known target, squad out and returning | name | All `campaign.rally.blocked.*` |
| Result of a command: the same status values | name | `campaign.rally.send-failed`, `.recall-failed` |
| Outcome: day and time of victory | integer, milliseconds | `campaign.victory.day`, `campaign.defeat.earlier-victory`, victory sound |
| Outcome: card dismissed | yes or no | Victory card |
| Outcome: day and time of defeat | integer, milliseconds | `campaign.defeat.day`, `.host-left`, defeat sound |
| Outcome: main building destroyed, no survivors left | yes or no, each | `campaign.defeat.main`, `.survivors` |
| People: two new activities | names | `camp.activity.assaulting`, `.assault-returning` |
| Spit in flight, only on explored ground: ID, position, speed | as arrows today | Spit picture |
| Impact, only on explored ground: ID, kind, position, time | short list | Splash and hit sound |
| Corpse, only on explored ground: zombie type | name | Bloater burst and stain; the time of death is sent today |

Already sent today: day, night, phase start and end, elapsed time, camp borders, building sites, players with name, slot and position, and the own carried money. Unknown portals, zombies on unexplored ground, queues, waves, defender releases and timers are never sent.

### Sound and its visible counterpart (UA-18)

There is no caption system in this phase. Every sound has something visible, so muted play loses nothing.

| Sound | Visible counterpart |
| --- | --- |
| Spit release and hit | Projectile and splash at the contact point |
| Bloater burst | Burst from the middle of the body to the sides and up, never below the ground, and a stain that ends on the ground line (U-109). It is only a picture, so it shows no hazard sign |
| Portal destruction, in hearing range only | The destruction clip. No text (U-12) |
| Victory | Victory card |
| Defeat | Defeat screen |
| Nightfall and dawn (delivered) | Clock text and sky |

Never played: retaliation, assault, recall, portal open, portal spawn and portal loop. Zombie voices, the spit release and the bloater burst are sounds of #36. The impact sound of a blow that meets a wall or a building comes from #40, and this phase adds the same for a portal (U-35, U-39); its picture is the blow itself.

## UI Considerations

Applicable state considerations resolved: 26 covered, 3 backstop, 0 unresolved. The copy for each state is in the Copywriting Contract.

| Category | Element(s) | Status | Resolution / Reason |
| --- | --- | --- | --- |
| empty | Both maps, only the start area explored | ✅ covered | Dark terrain with the camp, the borders and the players. No sign of unknown portals |
| empty | Rally with no known target | ✅ covered | The prompt reads "Next: no known portal", and the action line shows the price with "No known portal on this side." beside it. The same text shows for an unexplored next portal and for a side without portals |
| empty | Rally with no warriors | ✅ covered | Counts show 0, the squad shows 0 and 0, and the price shows with "No warriors are ready. A squad needs 8." |
| loading | Expanded map and strip before the first state | ✅ covered | The map shows "Loading the map…" and the strip shows unexplored ground. No old run is shown |
| loading | Rally request in flight | ✅ covered | The action line shows the pending text and further presses do nothing |
| loading | Clock and sky without clock data | ✅ covered | The day look shows and the clock plate stays empty |
| error | Map data unavailable | ✅ covered | The map shows its error text and Close map works |
| error | Send rejected | ✅ covered | The message row gives the reason and "No money was spent." The action line below shows the current offer |
| error | Recall rejected | ✅ covered | The message row gives the reason and does not mention money |
| error | Offer changes just before a press | ✅ covered | The new offer cannot be used for 1 s, and the host refuses a command whose terms no longer fit. Send never becomes Recall |
| error | Access lost during a request | ✅ covered | The prompt goes away and the rejection shows in the notice slot for 2 s |
| error | Host leaves after a defeat | ✅ covered | The guest's menu names the day of the defeat and that the host ended the session |
| populated | HUD, strip, prompt and card at 1280×720 | 🧪 backstop | Rendered run: no new element covers a delivered HUD element, a Close button or a tab, in play and over a full screen, and the strip is hidden there |
| populated | Six known portals and all defenses on both maps | ✅ covered | No two fixed markers overlap: wall and tower keep 2.6 px on the strip and 1.6 px on the expanded map, and all others stand further apart. Portal names use 152 px columns and portals stand 171 px or more apart |
| partial | Explored spans with gaps | ✅ covered | Each span is drawn on its own; the ground between stays unexplored |
| partial | Assault while other warriors are ready | ✅ covered | The side shows Recall or Returning and does not offer a second squad |
| partial | Victory with living zombies | ✅ covered | The card warns about them and play goes on around it |
| partial | One or two causes of defeat | ✅ covered | One line for each true cause |
| partial | Portal at 75 %, 40 % and zero health | ✅ covered | Each step has its own look; zero gives the clip by age, then the ruin |
| overflow | Four players at one place on the strip | 🧪 backstop | Rendered run: tokens spread in 24 px steps with ticks at the true positions and stay readable |
| overflow | Expanded map with four players and long text | ✅ covered | The terrain band shrinks to 64 px, then the part below the header scrolls |
| overflow | Victory card over an open panel | ✅ covered | Tabs, the panel's Close button and its input stay. A covered bag window closes with Escape. An item released over the card stays where it was |
| zero-one-many | Ready, out and returning warriors | ✅ covered | Texts have a form for one warrior. Zero ready warriors have their own text |
| zero-one-many | Players: one, two, four | ✅ covered | One lane and one token for each player with a living survivor |
| zero-one-many | Price and readiness at the limit | ✅ covered | Exactly the price and exactly eight ready enable Send; one less gives the reason |
| long-text | Player names | ✅ covered | Cut at 240 px with an ellipsis in the map lanes; numbers stay |
| long-text | Clock, prompt, cards and buttons with longer text | ✅ covered | Text wraps, boxes grow in the stated direction, buttons stack |
| long-text | The complete expanded catalog | 🧪 backstop | Rendered run with the expanded catalog: nothing clips or overlaps and every action is reachable |
| long-text | Unicode names | ✅ covered | Names such as Élodie show through the fallback font |

## Verification handoff

Pure tests can prove:

- positions of both maps, token spreading, the filter of unknown places;
- sun and moon place and colour for any time, and one body at a time;
- clock text for daylight, last 30 s and night;
- prompt state, reason order, text forms, the 1 s wait after a changed offer, and refused outdated commands;
- a drag released over the card, which moves nothing;
- E target choice with ties;
- portal look by health and age;
- card and screen content for each role, and the input owner table.

Existing tests that pin a changed text change in the same plan as the text, to equally exact checks. U-15 lists the countdown and the activities. U-18 lists the controls line and the number of required texts.

### Rendered checks

No calculation can confirm these. Look at them in the window runs, solo and with a host and one guest:

1. The 16 px strip: markers and digits readable, also during the damage tint; hidden while the inventory or the camp window is open.
2. The real height of the roster.
3. The prompt in the sky below the hint, with a clock of two lines, a transfer notice, a notice of three lines and a work bar in its place; no prompt while the victory card shows.
4. Night: zombies, arrows, spit and labels readable under the tint.
5. The sun and moon near the edges, where hills and forest hide them, and the look of the sun rim.
6. Parallax layers without a gap at both map ends.
7. Real widths of bold and Display text. Widths here were summed from the regular font without kerning.
8. The victory card above the inventory, camp window, site panel and map, with a bag window under it, with raised name labels, beside the spectator card, and below the transfer notice.
9. The change between aim cross and pointer over the card, no attack from a click on it, and no move from a drag released on it.
10. Damage looks of a portal, and the full destruction clip.
11. The longest normal texts: a blocked Send with each reason, each rejection in the prompt and in the notice slot, and the clock in the last 30 s of daylight.
12. Wall and tower side by side on both maps.
13. The expanded catalog on every new surface.

The four-player window variants stay with Phase 11. Follow the [local testing strategy](../../../docs/workflow/local-testing.md): review of the whole phase first, then one selected run.

The 11 rows of key `8` in the [asset handoff register](../../../src/godot-game/tools/asset-pipeline/handoff.json) are proven on the inspection previews (U-11). They add nothing to this contract.

## Conflicts and how they are resolved

| Conflict | Resolution |
| --- | --- |
| Phase 7 contract, UA-5: clock with a countdown, accepted by the creator on 2026-11-30. D-10 and AC-52 forbid a countdown | The locked Phase 8 specification wins (U-02). **Needs the creator's review** |
| Game specification 13: Tab as map key, retaliation feedback, a choice of assault target | M (D-10), no feedback (D-08) and one action for the next known portal (D-11) |
| `outcome.defeat` offers "Load a save", which does not exist yet | New texts now; Phase 9 adds the load action |
| D-12 keeps the guest's card until the host continues, so it can cover the middle of the guest's view for long | Kept as locked. The card is small, high and lets play go on |

No point of this contract conflicts with 08-SPEC.md.

## Registry Safety

| Registry | Blocks Used | Safety Gate |
| --- | --- | --- |
| none | none | not applicable: project-made Godot controls and packaged resources only |

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS

**Approval:** approved on 2026-12-22 by the UI checker in its second round, at `c2c08a40`. Its three remarks are applied here. On 2026-12-23 the look, the screen bands and the places over full screens were changed after U-49 and #40; no UI checker has read these changes yet.

## Assumptions

Made on 2026-12-22 in an unattended run. The creator has not answered them.

| ID | Choice | Reason |
| --- | --- | --- |
| UA-1 | Minimap strip at (24, 700, 1232, 16), below the action row; hidden under a full screen (U-49) | The only free place in play that shows the whole axis. The old second reason, that it stays visible under panels, holds only for the site panel and the map since #38 |
| UA-2 | Player token = shape, colour and number, spread in 24 px steps with ticks | Names do not fit in 16 px, and four players often stand together |
| UA-3 | Expanded map in the frame (24, 112, 1232, 528), with the strip's scale; no full screen (U-49) | Things keep the same place on both maps; the gain is height for names and lanes. The HUD and the strip stay visible |
| UA-4 | M does nothing while another panel is open; spectators may open the map, which hides their card | One panel at a time is the delivered rule, and a spectator still helps the team |
| UA-5 | Maps show no squads, camp survivors, or unfinished or destroyed defenses | The specification names camp, portals, defenses and teammates; more would crowd the strip |
| UA-6 | The clock shows the stage number of the data (0 to 4 today) and "Night is close" with "!" for 30 s | Same number as in the balance tables, and the delivered warning without its countdown |
| UA-7 | A shorter controls line with "M: Map", still in code | The hint has room for four lines; Phase 9 owns the full catalog |
| UA-8 | Arc path of sun and moon, a sun drawn in code, labels not darkened | Left to right as decided, clear of the HUD at the top, and no sun picture exists |
| UA-9 | Prompt at (320, 140, 640, 96), 24 px longer with a message, without buttons. Until 2026-12-28 it stood at y 544 | In the empty sky below the hint. The lower ground line left no band for it |
| UA-10 | "Ready" includes unarmed warriors; one reason at a time in a fixed order, beside the price; "Portal 1 (left)" with numbers counting outward from the camp | Matches the fill-in rule; the player gets one next step; the numbers follow the order in which players meet the portals |
| UA-11 | E: main building, then the nearest of rally and site, then the nearby target. A press sends only the shown command, and a changed offer waits 1 s | Extends the delivered order; the prompt always names what E does, and nobody recalls a paid squad by accident |
| UA-12 | Victory card at (424, 160, 432, 192), mouse only; at x 512 for spectators; a drag released on it is cancelled | Leaves tabs, panel Close buttons and the spectator card free, and moves below the transfer notice; focus would block movement; no item drops into a hidden cell |
| UA-13 | Main menu on the victory card uses the leave question of the in-run menu | One way out of a running game, and one wrong click ends nothing |
| UA-14 | Full defeat screen with a 500 ms input guard and its own texts; `outcome.defeat` stays for Phase 9 | A fight ends with clicks in progress; the old text offers loading |
| UA-15 | A guest whose host leaves after a defeat reads the result in the menu | Otherwise the guest never learns why the run ended |
| UA-16 | Portal damage has two looks and a short flash, no bar or number | The authored steps are enough, and a bar would be a new combat display |
| UA-17 | Two new activity texts in the People tab | A warrior in a squad needs a true activity there |
| UA-18 | No caption system | Each new sound already has a visible event |
