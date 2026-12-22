---
phase: "08"
slug: "zombie-campaign-and-outcomes"
status: draft
shadcn_initialized: false
preset: none
created: "2026-12-22"
---

# Phase 08 — UI Design Contract

## Authority and delivery boundary

Sources, strongest first:

1. [08-SPEC.md](08-SPEC.md): R14–R21 with AC-35 to AC-53. It is locked and wins over everything else.
2. [08-CONTEXT.md](08-CONTEXT.md): creator decisions D-08 to D-12.
3. [08-DECISIONS.md](08-DECISIONS.md): U-02, U-03, U-04, U-07, U-10 and U-12.
4. [Game specification §§3.4 and 13](../../../specs/0.1/initial-spec.md) and the [asset plan](../../../specs/0.1/assets-and-resources.md).

This contract extends the delivered Phase 6 and Phase 7 interface ([07-UI-SPEC.md](../07-camp-economy-and-development/07-UI-SPEC.md)). Where an older contract and the delivered code differ, the code governs.

Not in this phase: saving, loading, late join and the complete settings and text catalog (Phase 9); four-player window runs (Phase 11).

Draft pull request #36 is not part of this branch. It adds an in-run menu on Escape, bow draw and character sounds. This contract calls it "#36" and gives the rule before and after it lands. Nothing of #36 is built here (U-03).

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
| Font | Liberation Sans, bold through the theme's `Bold` variation, glyph fallback `Fallback.ttf`. Perfect DOS VGA 437 for the 32 px Display role |
| Theme | [InspectionTheme.tres](../../../src/godot-game/game/assets/ui/InspectionTheme.tres), loaded as the HUD and inventory do |

There is no `components.json`, Tailwind or PostCSS configuration. The shadcn gate and the component inventory do not apply.

Reuse these delivered helpers. The list is a guide, not a limit: `Surface`, `LabelAt`, `ButtonAt`, `Caption`, `BoundedHeading`, `Flow` and `Bounds` in [FoundationCampLayout.cs](../../../src/godot-game/game/foundation/camp/FoundationCampLayout.cs), and the camp and HUD notice slot. The inspection hub's map and outcome samples show the idea only; do not reuse or change those classes.

## Spacing Scale

Unchanged. Every value is a multiple of 4.

| Token | Value | Phase 8 usage |
| --- | --- | --- |
| xs | 4px | Gap between action row and minimap, gap below the minimap, icon to text |
| sm | 8px | Prompt top and bottom padding, `Surface` backing inset, gap between rows of a group |
| md | 16px | Card padding, prompt column gutter, gap between two buttons |
| lg | 24px | One Body text line, defeat card padding |
| xl | 32px | Player lane, legend row, rally action line, side padding of a button (16 + 16) |
| 2xl | 48px | Map header row, card and defeat buttons |
| 3xl | 64px | Sun diameter, smallest height of the terrain band |

Exceptions:

- The minimap strip ends 4 px above the screen edge, not 24 px (UA-1). It is the only free place that no panel covers.
- **Close map** uses the delivered 40 px header slot at y 4 and draws 42 px tall, like **Close camp**.
- Marker sizes come from the art: portal 15×12, camp 13×11, moon 42×42. They are drawn at ×1 or ×2 without smoothing.

## Typography

| Role | Size | Weight | Line height | Phase 8 usage |
| --- | --- | --- | --- | --- |
| Body | 16px | 400 | 1.5 | Clock, hint, prompt text, map names and legend, card text, player digits (700) |
| Label | 20px | 400 | 1.5 | Buttons, rally title |
| Heading | 24px | 700 | 1.2 | Map title, victory title |
| Display | 32px | 400 | 1.2 | Defeat title |

Sizes: 16, 20, 24 and 32. Weights: 400 and 700. No text is smaller than 16 px. Numbers show in full with invariant digits.

## Color

The palette is unchanged. The 60/30/10 split applies to interface surfaces, not to the world, the map or the sky.

| Role | Value | Usage |
| --- | --- | --- |
| Dominant (60%) | `#18252B` | Map, prompt, victory and defeat surfaces at 88 %, clock and token plates |
| Secondary (30%) | `#35433F` | Rally action line, map player lanes, button fills of the theme |
| Accent (10%) | `#F0C46A` | Reserved list below |
| Destructive | `#B84740` | Not used in this phase |

| Supporting role | Value | Usage |
| --- | --- | --- |
| Text and essential markers | `#F4F2E8` | All text, camp border, walls, towers, position ticks, own-token outline |
| Disabled fill | `#2F3331` | Action line when E does nothing |
| Warning emphasis | `#FFB39E` | Clock in the last 30 s of daylight, reason in the rally prompt |
| Map unexplored / explored | `#151C20` / `#59714C` | Terrain on both maps |
| Players 1–4 | `#F0C46A` square, `#74BDE0` triangle, `#DB91B8` diamond, `#A3CC83` cross | Map tokens, always with a number |
| Sun disc / rim | `#FFF3C4` / `#4A3218` | Sky only |

Accent reserved for:

1. The 4 px keyboard focus outline of the theme.
2. The 4 px left edge of the rally action line, only while E does something.

Player 1 has the same yellow as its identity colour. That is an identity, not an accent.

Contrast, calculated from the values above:

| Pair | Ratio | Need |
| --- | --- | --- |
| Text on dominant / on secondary | 13.98 / 9.24 | 4.5 |
| Warning emphasis on dominant | 9.11 | 4.5 |
| Text and markers on explored / unexplored | 4.81 / 15.35 | 4.5 |
| Explored against unexplored | 3.19 | 3.0 |
| Player colours on dominant | 6.54 to 9.57 | 3.0 |
| Sun rim on day / dawn sky | 4.67 / 3.65 | 3.0 |

Player colours do not reach enough contrast on explored ground (yellow 3.29, others less). For that reason every token sits on a dark plate. Colour is never the only signal: players have a shape and a number, a ruin has its own picture, a night warning has "!" and words, a blocked action has a reason and no "E:".

## Copywriting Contract

Style: short, plain sentences. Money reads `{n} money`. Sides use the delivered words `camp.side.left` and `camp.side.right`, in the delivered pattern "Tower 1 (left)". Portal 1 is nearest to the camp.

Every string below is a row in [en.json](../../../src/godot-game/game/content/text/en.json), except the two marked "in code". New keys start with `campaign.`. Add every ID to `FoundationCampCopy.RequiredIds`. New placeholders for `TYPES` in the text tool: `stage`, `stationed`, `needed`, `melee`, `unarmed` as integers and `portal` as text.

### Actions and main states

| Element | Copy |
| --- | --- |
| Primary action, rally | **E: Send squad · {price} money** |
| Primary action, victory | **Continue** |
| Primary action, defeat | **New run** (solo, host), **Main menu** (guest) |
| Primary action, map | **M** opens, **Close map** closes |
| Empty state | Map with nothing explored: a dark strip with the legend and "Only explored places are shown. Zombies never appear on the map." Rally with no target: "No known portal on this side." |
| Loading state | **Loading the map…** |
| Error state | **Map unavailable. Close it and press M to try again.** Rally rejection: **Send squad not completed: {reason}. No money was spent.** |
| Destructive confirmation | This phase adds none. Send is a priced direct action, like every purchase of Phase 7. Recall is free. Main menu on the victory card uses the existing leave path (UA-13) |

### Clock, hint and HUD

| Key | Text | Note |
| --- | --- | --- |
| `camp.clock.day` | Day {day} · Daylight · Stage {stage} | Changed: no countdown (U-02) |
| `camp.clock.night` | Day {day} · Night · Stage {stage} | Changed |
| `campaign.clock.night-close` | Day {day} · Night is close · Stage {stage} | New, last 30 s of daylight |
| `campaign.hud.close-map-first` | Close the map first (M). | Tooltip and description of the disabled **Open inventory** |
| in code | Move: A / D or arrows. M: Map. Esc: Main menu. | Solo and guest. Replaces the delivered line (UA-7) |
| in code | Move: A / D or arrows. M: Map. Esc: End session and return to main menu. | Host. After #36 all roles read "… M: Map. Esc: Menu." |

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

| Key | Text | Forms zero / one, where they differ |
| --- | --- | --- |
| `campaign.rally.name` | Rally point ({side}) | |
| `campaign.rally.next` | Next: {portal} | |
| `campaign.rally.next-none` | Next: no known portal | |
| `campaign.rally.target` | Target: {portal} | |
| `campaign.rally.counts` | Stationed {stationed} · Ready {count} | same text in all forms |
| `campaign.rally.squad` | Squad: {melee} melee · {archers} archers | |
| `campaign.rally.squad-unarmed` | Squad: {melee} melee · {archers} archers · {unarmed} unarmed | |
| `campaign.rally.out` | Squad out: {count} warriors | "Squad out: no warriors" / "Squad out: {count} warrior" |
| `campaign.rally.send` | E: Send squad · {price} money | |
| `campaign.rally.recall` | E: Recall squad · free | |
| `campaign.rally.returning` | Returning · {count} warriors on the way | "Returning · no warriors on the way" / "Returning · {count} warrior on the way" |
| `campaign.rally.sending` / `.recalling` | Sending squad… / Recalling squad… | |
| `campaign.rally.sent` | Squad sent to {portal}. | |
| `campaign.rally.recalled` | Squad recalled. {count} warriors are returning. | "Squad recalled. No warriors are returning." / "Squad recalled. {count} warrior is returning." |
| `campaign.rally.blocked.ready` | Only {count} of {needed} warriors are ready. | "No warriors are ready. A squad needs {needed}." / "Only {count} of {needed} warriors is ready." |
| `campaign.rally.blocked.target` | No known portal on this side. | |
| `campaign.rally.blocked.out` | A squad is already out on this side. | |
| `campaign.rally.blocked.returning` | The last squad is still returning. | |
| `campaign.rally.blocked.changed` | The offer changed. Check it and press E again. | |
| `campaign.rally.blocked.reach` | You are out of reach. | |
| `campaign.rally.blocked.unavailable` | The rally point is unavailable. | Any other status |
| `campaign.rally.action.send` | Send squad | Fills {action} of the delivered `camp.error.not-completed` |
| `campaign.rally.recall-failed` | Squad not recalled: {reason}. | Never mentions money |
| `campaign.rally.recall-late` | The squad is already returning. | |
| `camp.money.need` (exists) | Need {price} carried money; you carry {money}. | |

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
| Control-transfer notice | (424, 112, 432, 42) | z 53 | delivered |
| Panels: inventory, camp | (24, 112, 1232, 528) | z 50 | delivered |
| **Expanded map** | (24, 112, 1232, 528) | z 50 | new |
| **Victory card** | (424, 160, 432, 192), LAN 216 high | z 56 | new |
| **Rally prompt** | (320, 544, 640, 96) | z 15 | new |
| Action row | (24, 648, 1232, 48) | HUD | delivered |
| **Minimap strip** | (24, 700, 1232, 16) | HUD | new |
| In-run menu | full screen | z 57 | #36 |
| Damage tint | 14 px screen edges | z 58 | delivered |
| **Defeat screen** | full screen, card (344, 204, 592, up to 312) | z 59 | new |

Calculated separation:

| New element | Nearest neighbours | Result |
| --- | --- | --- |
| Minimap y 700–716 | Action row ends y 696, spectator card ends y 696, panels end y 640 | 4 px clear. The damage tint covers y 706–720 for 250 ms |
| Prompt y 544–640, x 320–960 | Ground line y 540, action row starts y 648 | 4 px below the characters' feet, 8 px above the row. Hidden while a panel is open |
| Victory card y 160–376, x 424–856 | Hint ends y 133, transfer notice ends y 154, panel header ends y 160, roster starts x 936, name labels start y 388 | Clear of all. It leaves the tabs and every Close button free |
| Victory card for a spectator, y 112–328 | Spectator card starts about y 342 | About 14 px clear |
| Map | Same frame as the camp window; only one of them is open | No overlap with HUD, roster below y 112 excepted |

The roster is the one delivered risk. Its labels take the 24 px theme font. With four players its last row may reach about y 170 and lie under a panel's header row. This exists today; the map inherits it.

Godot sends the mouse to the control that comes last in the tree, whatever its z is. The victory card and the defeat screen must therefore be later children than every panel. The #36 menu moves itself to the front when it opens, so it stays above the card.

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
| Camp | `camp-map` | always |
| Tower | cream triangle | complete, not destroyed, on explored ground |
| Wall | cream bar | complete, not destroyed, on explored ground |
| Portal | `portal-map`, or `portal-map-ruin` after destruction | on explored ground |
| Player | shape in player colour with the slot number, on a dark plate | the player controls a living survivor |

Never shown, on either map and for no role: zombies, waves, defenders, portals or sites on unexplored ground, animals, corpses, loot, camp survivors, squad positions, and unfinished or destroyed defenses. There is no "?" or empty slot for an unknown portal, because that would tell that one exists. The map model receives only filtered data, so logs and drivers cannot leak it either.

An explored place stays explored when players leave or switch survivors. Watching a teammate reveals nothing.

### Minimap strip (UA-1, UA-2)

- Rectangle (24, 700, 1232, 16). No title, no legend, no tooltip. It ignores the mouse and never takes focus.
- Markers have their original size. Wall 4×12, tower 6 wide and 8 high.
- A player token is 24×16: a 12 px shape, then a 16 px bold digit, on a dark plate. The own token has a 1 px cream outline and is drawn last.
- Tokens closer than 24 px move apart in slot order, centred on their mean position and kept inside the strip. A 2 px cream tick stays at each true position. Four tokens together are 96 px wide and may cover the camp; the expanded map shows them apart.
- The strip shows in play, for spectators and under every panel. The defeat screen hides it. Before the first state it shows only unexplored ground.

### Expanded map (UA-3, UA-4, UA-5)

Frame: a `Surface` at (24, 112, 1232, 528). Positions below are inside this frame. The map x is `616 + 1.9 × u`.

| Part | y | Content |
| --- | --- | --- |
| Header | 4–46 | "Camp map" at x 16; **Close map** ends 8 px from the right edge, about 128 px wide |
| Portal names | 56–80 | Name of each known portal, centred on it, in a 152 px column |
| Terrain band | 88–216 | Same layers, markers at ×2: portal 30×24, camp 26×22, wall 8×24, tower 12 wide |
| Player lanes | 224–352 | One 32 px lane per player with a living survivor, in slot order: token at the true x, then "P2 · Name", and a 2 px line up to the band. No spreading is needed |
| Legend | 16 px below the lanes, at most 368–432 | 9 entries in 5 columns of 227 px and 2 rows of 32 px, each with its picture |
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
| M while inventory, camp window, site panel or #36 menu is open | Nothing. One panel at a time |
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
- The stage is the number of the campaign data, 0 to 4.
- A longer text wraps. The plate grows by 24 px per line, and the hint moves down by the same amount.
- Spectators see the clock. The defeat screen shows its own day.
- The hint keeps its four lines. The new controls line plus the longest delivered second line measures four lines in every role, before and after #36.
- When a rally is the E target, the hint names no site. The prompt says what E does.
- Before #36, the hint leaves out its "Esc:" part while only the victory card is open, because Escape does nothing then.

### Sky and backdrop (UA-8)

All of it is drawn as children of the `Sky` control, behind the world, in this order: sky colour, clouds, sun and moon, hills, middle forest, near forest.

- Progress: `p = (Elapsed − PhaseStartedAt) / (PhaseEndsAt − PhaseStartedAt)`, limited to 0–1. It uses the lengths of the state, not 600 s and 300 s.
- The body's centre is at `x = 1280 × p`, `y = 440 − 240 × sin(π × p)`. It rises at the left edge, is highest at y 200 and sets at the right edge.
- Daylight shows only the sun. Night shows only the moon. They never show together.
- Sun: a 64 px disc with a 2 px rim, drawn in code because no sun picture exists. Moon: the 42 px picture at ×2.
- Sun and moon do not move with the camera. Clouds do not drift. Hills, middle forest and near forest move with the authored factors 0.12, 0.35 and 0.7 and reach past both map ends without a gap.
- Colour: the place in the cycle is `p × 2/3` by day and `2/3 + p × 1/3` by night. Colours blend between the five authored light keys.
- The tint applies to the world and the backdrop. HUD, prompt, maps and cards keep full brightness. Name labels, target markers and work cues in the world also keep it.
- Without clock data the day look shows.
- No text, bar or number belongs to the sky.

### Rally banner and prompt (UA-9, UA-10, UA-11)

**Banner.** `banner-pole` with the `banner-0` to `banner-5` loop stands on the ground at the published rally position. It moves at once when the border moves. It looks the same on both sides and in every order state.

**Which target E uses.**

1. The main building.
2. The nearest of rally and building site. At equal distance the smaller ID wins.
3. The single nearby target.

Only the winner shows a prompt or hint. A tower stands 1 u from the rally, so one step changes the winner. The prompt and the order always carry the same rally ID, portal and price.

**Panel.** A `Surface` at (320, 544, 640, 96). It ignores the mouse, has no buttons and takes no focus.

| Row | Left column (16, 296 wide) | Right column (328, 296 wide) |
| --- | --- | --- |
| y 8, 24 high | `campaign.rally.name`, 20 px | Next portal; during an assault the target |
| y 32, 24 high | Stationed and ready | Planned squad; during an assault the warriors out |
| y 56, 32 high | Action line across both columns, 608 wide, text inset 8 | |

- "Stationed" counts the warriors allocated to this side. "Ready" counts those who could join now, including unarmed ones.
- The planned squad shows the warriors who would go now, at most eight. With nobody ready it reads "0 melee · 0 archers". The unarmed part appears only when it is above zero.
- Longer text wraps. The panel then grows upward; its lower edge stays at y 640.
- The prompt is shown while the rally is the E target and gameplay owns input. It stays with only the victory card open. It is hidden under every panel, the map, the in-run menu and the defeat screen, and for spectators.

**Action line.**

| State | Text | Look | E |
| --- | --- | --- | --- |
| Ready | `campaign.rally.send` | Secondary fill, accent edge | Sends once |
| No known target, all destroyed, or next one unexplored | `campaign.rally.blocked.target` | Disabled fill, reason in warning colour | Nothing is sent |
| Too few ready | `campaign.rally.blocked.ready` | Same | Nothing is sent |
| Too little carried money | `camp.money.need` | Same | Nothing is sent |
| Squad out | `campaign.rally.recall` | Secondary fill, accent edge | Recalls once, free |
| Squad returning | `campaign.rally.returning` | Disabled fill, cream text | Nothing is sent |
| Request in flight | `campaign.rally.sending` / `.recalling` | Disabled fill, cream text | Ignored |
| Accepted | `campaign.rally.sent` / `.recalled` for 2 s | Secondary fill, no accent edge | Ignored for these 2 s |
| Rejected | Reason sentence, until E is pressed again or the prompt goes away | Warning colour | The next press clears it and uses the current offer |

- One reason shows at a time, in this order: returning, squad out, target, ready count, money.
- The reason for a missing target never tells whether an unknown portal exists.
- The stash is not mentioned. Only the money the player carries counts.
- One fresh press is one command. A held key, a repeat or a second press in flight sends nothing.
- "Returning" stays until every living member can be allocated again, even when other warriors are ready. If nobody is left, the line goes straight to the normal state.
- **Access lost.** Walking away removes the prompt without a message. If a request was in flight and is rejected, the reason appears in the notice slot (24, 76, 580, 36) for 2 s. An accepted one needs no notice; the prompt shows it on return.
- If the border moves, the prompt follows the new position and closes when it is out of reach.
- If two players press at once, one order is accepted. The other player reads "A squad is already out on this side."

The People tab shows squad members as "Out with the squad" or "Returning from the assault". No other place announces a squad.

### Portals in the world (UA-16)

| State | Rule | Look |
| --- | --- | --- |
| Intact | Health above 75 % | Back, front and the idle loop |
| Damaged | 75 % or less | First debris set; loop at 75 % brightness |
| Badly damaged | 40 % or less | Both debris sets; loop at 50 % brightness with a flicker |
| Destroying | First 7.571 s after destruction | Frame of the destruction clip by age |
| Ruin | Later, for ever | Permanent ruin |

- A living portal that loses health brightens for 150 ms. Flicker and flash stay at or below three per second.
- There is no health bar and no health number.
- People can pass as soon as the portal is destroyed, while the clip still plays.
- The map picture changes at the same time. Nothing else tells anyone.

### Victory card (UA-12, UA-13)

A `Surface` at (424, 160, 432, 192), with 16 px padding and 400 px of text width. In LAN it is 24 px higher for the note. For a spectator it starts at y 112, clear of the spectator card.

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
- It never owns the keyboard. Movement, attack, E, M, I and 1–4 work as if it were not there. The buttons have no focus mode and Tab does not reach them. Play needs the mouse anyway.
- **Click-through.** The card takes every click on its surface. A button acts only when press and release are both on it. A press that starts on the card never attacks or draws a bow. A press that starts outside belongs to the world until its release.
- While the pointer is over the card, the aim cross is hidden and the normal pointer shows, also with a bow.
- **Above a panel.** The open panel stays open and keeps its input and focus. The card covers part of its content but not its tabs or its Close button. On the map it covers the centre, so a guest may see the camp only on the strip until the host continues.
- **Escape.** With a panel or the map open, Escape belongs to that panel. With only the card open, Escape does nothing before #36 and opens the in-run menu after it. It never closes the card and never leaves the run.
- **Main menu.** Solo ends the run. Host ends the session. Guest leaves alone. Before #36 it acts at once, like Escape today. After #36 it opens that menu's leave question.
- With longer text the card grows downward and may widen to 560 px, centred on x 640. Buttons that no longer fit side by side stack.
- If the hint is taller than normal, the card starts 8 px below it.

### Defeat screen (UA-14, UA-15)

A dark cover over the whole view (`#18252B` at 88 %) and a centred `Surface`, 592 px wide with 24 px padding.

Order from the top: title (40), gap 8, day (24), one line per cause (24 each), gap 8, earlier victory if there was one (24), next step (24), LAN note (24), gap 16, buttons (48). The tallest normal case is 312 px, y 204–516.

| Role | Texts | Buttons |
| --- | --- | --- |
| Solo | `campaign.defeat.next` | **New run**, **Main menu** |
| Host | `campaign.defeat.next`, host note | **New run**, **Main menu** |
| Guest | Guest note | **Main menu** |

- Both causes show when both are true in the same resolved moment, main building first.
- The day is the day of the defeat. A victory in the same moment is never mentioned, because it was not awarded.
- The screen closes the inventory, camp window, site panel, map, #36 menu, victory card, prompt and spectator card. "Waiting for a survivor" never shows after a defeat.
- It takes all input. Escape, E, I, M and 1–4 do nothing. The last state stays behind it and no later message brings play back.
- Buttons accept input 500 ms after the screen appears, and only from a new press. Attack clicks or a held Enter cannot press them. They are drawn disabled until then.
- Focus starts on the first button after the 500 ms. Tab, arrow keys and Shift+Tab move between the buttons and wrap. Enter and Space press.
- Two buttons are 272×48 each with 16 px between them. One button is 560 px wide.
- **New run** leaves the finished run and starts a new one in the same mode. A new host session needs the guests to join again.
- If the host leaves first, the guest's menu shows `campaign.defeat.host-left` in its message line.
- Longer text wraps, buttons stack, and the card stays centred. The expanded catalog needs about 536 px.

### Order of input owners

| Open | Escape | M | E, I, 1–4, movement, attack |
| --- | --- | --- | --- |
| Nothing | Delivered rule; in-run menu after #36 | Opens the map | Play |
| Victory card only | Nothing; in-run menu after #36 | Opens the map | Play, outside the card |
| Map, with or without the card | Closes the map | Closes the map | Consumed |
| Panel, with or without the card | That panel's step | Consumed | That panel's rules |
| In-run menu (#36) | Its own step | Consumed | Consumed |
| Defeat | Nothing | Nothing | Nothing |

### Spectators

| Element | Rule |
| --- | --- |
| Clock, minimap, sky | Shown and live |
| Expanded map | M opens it; same content as for everyone |
| Rally prompt, E actions | None. No spectator request is ever sent |
| Victory card | Shown; host may continue; Main menu follows the role |
| Defeat | Same screen as for the role |
| Camera | Delivered follow rules. It reveals nothing |

### Sound and its visible counterpart (UA-18)

There is no caption system in this phase. Every sound has something visible, so muted play loses nothing.

| Sound | Visible counterpart |
| --- | --- |
| Spit release and hit | Projectile and splash at the contact point |
| Bloater burst | Burst and stain at the corpse. It is only a picture, so it shows no hazard sign |
| Portal destruction, in hearing range only | The destruction clip. No text (U-12) |
| Victory | Victory card |
| Defeat | Defeat screen |
| Nightfall and dawn (delivered) | Clock text and sky |

Never played: retaliation, assault, recall, portal open, portal spawn and portal loop. Zombie voices belong to #36.

## UI Considerations

Applicable state considerations resolved: 25 covered, 3 backstop, 0 unresolved. The copy for each state is in the Copywriting Contract.

| Category | Element(s) | Status | Resolution / Reason |
| --- | --- | --- | --- |
| empty | Both maps, only the start area explored | ✅ covered | Dark terrain with the camp, the borders and the players. No sign of unknown portals |
| empty | Rally with no known target | ✅ covered | The prompt reads "Next: no known portal" and "No known portal on this side." The same text shows for an unexplored next portal and for a side without portals |
| empty | Rally with no warriors | ✅ covered | Counts show 0, the squad shows 0 and 0, and the zero form of the ready reason shows |
| loading | Expanded map and strip before the first state | ✅ covered | The map shows "Loading the map…" and the strip shows unexplored ground. No old run is shown |
| loading | Rally request in flight | ✅ covered | The action line shows the pending text and further presses do nothing |
| loading | Clock and sky without clock data | ✅ covered | The day look shows and the clock plate stays empty |
| error | Map data unavailable | ✅ covered | The map shows its error text and Close map works |
| error | Send rejected | ✅ covered | The line gives the current reason and "No money was spent." The offer refreshes |
| error | Recall rejected | ✅ covered | The line gives the reason and does not mention money |
| error | Access lost during a request | ✅ covered | The prompt goes away and the rejection shows in the notice slot for 2 s |
| error | Host leaves after a defeat | ✅ covered | The guest's menu names the day of the defeat and that the host ended the session |
| populated | HUD, strip, prompt and card at 1280×720 | 🧪 backstop | Rendered run: no new element covers a delivered HUD element, a Close button or a tab |
| populated | Six known portals and all defenses on both maps | ✅ covered | Each has its own place. Portal names use 152 px columns and portals stand 171 px or more apart |
| partial | Explored spans with gaps | ✅ covered | Each span is drawn on its own; the ground between stays unexplored |
| partial | Assault while other warriors are ready | ✅ covered | The side shows Recall or Returning and does not offer a second squad |
| partial | Victory with living zombies | ✅ covered | The card warns about them and play goes on around it |
| partial | One or two causes of defeat | ✅ covered | One line for each true cause |
| partial | Portal at 75 %, 40 % and zero health | ✅ covered | Each step has its own look; zero gives the clip by age, then the ruin |
| overflow | Four players at one place on the strip | 🧪 backstop | Rendered run: tokens spread in 24 px steps with ticks at the true positions and stay readable |
| overflow | Expanded map with four players and long text | ✅ covered | The terrain band shrinks to 64 px, then the part below the header scrolls |
| overflow | Victory card over an open panel | ✅ covered | The card covers content only. Tabs, Close and the panel's input stay |
| zero-one-many | Ready, out and returning warriors | ✅ covered | Texts have zero, one and other forms |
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
- prompt state, reason order and text forms;
- E target choice with ties;
- portal look by health and age;
- card and screen content for each role, and the input owner table.

Existing tests that pin a changed text change in the same plan as the text. U-15 lists the countdown and the activities. The controls line (`headless.cjs`, `camp-drivers.test.cjs`) and the number of required texts (`CampCopyTests`) are not in that list; they need their own decision entry before their tests change.

### Rendered checks

No calculation can confirm these. Look at them in the window runs, solo and with a host and one guest:

1. The 16 px strip: markers and digits readable, also during the damage tint.
2. The real height of the roster with its 24 px font.
3. The prompt on the ground below the characters, with loot and work cues near a rally.
4. Night: zombies, arrows, spit and labels readable under the tint.
5. The sun and moon near the edges, where hills and forest hide them, and the look of the sun rim.
6. Parallax layers without a gap at both map ends.
7. Real widths of bold and Display text. Widths here were summed from the regular font without kerning.
8. The victory card above the inventory, camp window, site panel and map, and its distance to the spectator card.
9. The change between aim cross and pointer over the card, and no attack from a click on it.
10. Damage looks of a portal, and the full destruction clip.
11. The expanded catalog on every new surface.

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

- [ ] Dimension 1 Copywriting: PASS
- [ ] Dimension 2 Visuals: PASS
- [ ] Dimension 3 Color: PASS
- [ ] Dimension 4 Typography: PASS
- [ ] Dimension 5 Spacing: PASS
- [ ] Dimension 6 Registry Safety: PASS
- [ ] Dimension 7 Inventory Provenance: PASS

**Approval:** pending

## Assumptions

Made on 2026-12-22 in an unattended run. The creator has not answered them.

| ID | Choice | Reason |
| --- | --- | --- |
| UA-1 | Minimap strip at (24, 700, 1232, 16), below the action row | The only free place that shows the whole axis and stays visible under panels |
| UA-2 | Player token = shape, colour and number, spread in 24 px steps with ticks | Names do not fit in 16 px, and four players often stand together |
| UA-3 | Expanded map in the camp window frame, with the strip's scale | Things keep the same place on both maps; the gain is height for names and lanes |
| UA-4 | M does nothing while another panel is open; spectators may open the map, which hides their card | One panel at a time is the delivered rule, and a spectator still helps the team |
| UA-5 | Maps show no squads, camp survivors, or unfinished or destroyed defenses | The specification names camp, portals, defenses and teammates; more would crowd the strip |
| UA-6 | The clock shows the stage number of the data, 0 to 4, and "Night is close" with "!" for 30 s | Same number as in the balance tables, and the delivered warning without its countdown |
| UA-7 | A shorter controls line with "M: Map", still in code | The longer line would need five lines for a host; #36 changes the same line and Phase 9 owns the full catalog |
| UA-8 | Arc path of sun and moon, a sun drawn in code, labels not darkened | Left to right as decided, clear of the HUD at the top, and no sun picture exists |
| UA-9 | Prompt at (320, 544, 640, 96), without buttons | Close to the player, on empty ground, never under the mouse in a fight |
| UA-10 | "Ready" includes unarmed warriors; one reason at a time in a fixed order; "Portal 1 (left)" | Matches the fill-in rule and the delivered name pattern, and the player gets one next step |
| UA-11 | E: main building, then the nearest of rally and site, then the nearby target | Extends the delivered order; the prompt always names what E does |
| UA-12 | Victory card at (424, 160, 432, 192), mouse only; 48 px higher for spectators | Leaves tabs, Close buttons, notices and name labels free; focus would block movement |
| UA-13 | Main menu on the victory card asks nothing before #36 and uses its question afterwards | D-12 keeps the existing leave behavior |
| UA-14 | Full defeat screen with a 500 ms input guard and its own texts; `outcome.defeat` stays for Phase 9 | A fight ends with clicks in progress; the old text offers loading |
| UA-15 | A guest whose host leaves after a defeat reads the result in the menu | Otherwise the guest never learns why the run ended |
| UA-16 | Portal damage has two looks and a short flash, no bar or number | The authored steps are enough, and a bar would be a new combat display |
| UA-17 | Two new activity texts in the People tab | A warrior in a squad needs a true activity there |
| UA-18 | No caption system | Each new sound already has a visible event |
