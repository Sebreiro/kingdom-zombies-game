---
phase: "09"
slug: "persistence-and-complete-player-experience"
status: approved
shadcn_initialized: false
preset: none
created: "2026-12-29"
reviewed_at: "2026-12-29"
---

# Phase 09: UI Design Contract

## Authority and delivery boundary

Sources, strongest first:

1. [09-CONTEXT.md](09-CONTEXT.md): creator decisions D-01 to D-16. Where it narrows a sentence of the specification of the phase, it wins.
2. [09-DECISIONS.md](09-DECISIONS.md): U-03 to U-05, U-08 and U-10 to U-15. They settle what the sources left open or where they disagree.
3. [09-SPEC.md](09-SPEC.md): R1 to R27 with E-01 to E-53, N-01 and N-02. It is locked. U-03 corrects R25 and E-53.
4. [Game specification](../../../specs/0.1/initial-spec.md), sections 10, 11, 13 and the dated amendments in 17. A later amendment wins over the sentence it replaces.
5. [08-UI-SPEC.md](../08-zombie-campaign-and-outcomes/08-UI-SPEC.md) and the delivered code. Where an older contract and the code differ, the code governs.

The reasons behind the client rules are in [09-RESEARCH-CLIENT.md](09-RESEARCH-CLIENT.md).

This contract covers the main menu, the run settings screen, the Load screen, saving in the in-run menu, the notices, joining, the name label of a player in the world, the defeat screen, the critical warnings, the panel order, the target selector and the text catalog.

Not in this phase: display settings, interface scale, Load in the in-run menu, a waiting lobby, a locale switch, inventory filters, listening verdicts, four-player window tests.

**State only.** Every view shows the latest accepted state. A repeated message, a load or a late join never replays a notice.

**The world never stops.** No surface here pauses the game, in solo play too (R20). The start menu screens run without a world behind them.

**Private data.** A save holds no network address (N-01). No message to a guest names a file or folder of the host (N-02). Save errors are shown to the host only.

**The key E.** "E" in this contract means the key bound to Interact. `ControlCopy.Current` puts the bound key into every text that ships with "(E)" or "E:", as it does today. Without a bound key the text drops that part.

Choices that the sources left open are marked **UA-n** and listed in [Assumptions](#assumptions).

All positions are calculated from the layout code for a view of 1280×720. Nothing was rendered for this contract. Text widths were calculated from the metrics of `LiberationSans.ttf`. The start menu uses the default font of Godot, which can be wider. [Rendered checks](#rendered-checks) lists what a calculation cannot prove.

## Design System

| Property | Value |
| --- | --- |
| Tool | none |
| Preset | not applicable (native Godot 4.7.2 / C# project, no web UI) |
| Component library | none. Godot Controls, the two packaged themes and the layout helpers of the project |
| Icon library | Packaged `status.*` glyphs for warning and waiting. No new picture is needed |
| Font | Start menu screens: the font of the start menu. In-run menu: `InspectionTheme.tres`. Surfaces inside a run: the theme of `FoundationInventoryArt` |

There is no `components.json`, Tailwind or PostCSS configuration. The shadcn gate and the component inventory do not apply.

Three looks exist and stay apart (section 17.6):

| Look | Surfaces of this phase |
| --- | --- |
| **Start look**: sub-theme of `Foundation.tscn` | Main menu, run settings, Load, LAN sessions, join loading |
| **Menu look**: `InspectionTheme.tres`, wood frames | In-run menu with Save, exit pages, Settings page opened from the main menu |
| **Run look**: `StylePalette`, `Surface`, `StyleDecor.Notice` | Save notices, session notices, entry notice, target selector, defeat screen |

Reuse `StyleDecor.Notice`, `StyleDecor.AddBackdrop`, `Surface`, `OutcomeLayout`, the card of `RunMenuPanel` and the rows of the LAN sessions screen. The list is a guide, not a limit.

## Spacing Scale

Every value is a multiple of 4.

| Token | Value | Usage in this phase |
| --- | --- | --- |
| xs | 4 px | Between the two lines of a list row |
| sm | 8 px | Between rows, between stacked notices, inside a notice |
| md | 16 px | Between buttons, between columns, inside panels |
| lg | 24 px | Screen margin at top and bottom, inside cards |
| xl | 32 px | Height of a group heading, side padding of the in-run menu card |
| 2xl | 48 px | Height of a button, a field and a stepper |
| 3xl | 64 px | Smallest height of a list row, pitch of the main menu buttons |

Exceptions: the target selector uses rows of 44 px, like the delivered list of nearby inventories. A notice is 36 px high, as delivered.

Delivered positions that are no multiple of 4 stay as they are:

| Delivered part | Values |
| --- | --- |
| Entry notice in play, in the place of "Control transferred" | y 141, height 42 |
| Spectator card, place of the Respawn button | x 14, y 54, height 46 |
| Key hints, drop field and alarm sign of a full screen | x 318 to 950, y 654 to 712 |
| Lower end of the player roster | about y 170 with four players |

## Typography

| Role | Size | Weight | Line height | Usage |
| --- | --- | --- | --- | --- |
| Body | 16 px | 400 | 22 px | Labels above fields, ranges, facts, reasons, notices |
| Control | 20 px | 400 | 28 px | Buttons narrower than 200 px and the exceptions below, row labels, save labels, run names in lists |
| Heading | 24 px | 700 for headings, 400 for buttons | 28 px | Pane headings, buttons of 200 px and more, card titles |
| Display | 32 px | 700 | 40 px | Screen titles |

Four sizes and two weights. Size 11 px stays on item tiles only.

The font of the engine has one file with the weight 600. The start screens make both weights from it: thinner for 400 and bolder for 700. So no second font is needed, and letters of every language get them (U-191). On these screens each text of 24 px and more is a heading, but not a button. In the run the pixel fonts of `StyleFonts` stay as delivered.

Two groups of buttons keep 20 px at any width: the buttons of the in-run menu (440 px wide, in the pixel font of its theme) and the buttons of the defeat screen, also when they stack to 544 px.

## Color

Start look:

| Role | Value | Usage |
| --- | --- | --- |
| Dominant (60 %) | `#18252B` | Background of every start screen |
| Secondary (30 %) | `#35433F`, hover `#44554F`, pressed `#252F2C`, disabled `#2F3331` | Buttons, fields, list rows, side panels |
| Accent (10 %) | `#F0C46A` | Only: the focus ring, the fill of the one main button of a screen, the bar at the left of the selected row, the bar at the left of the recovery line, the "Changed" mark |
| Error | `#FFB39E` | Text of errors and of rows that cannot be used, border of an invalid field. A sentence that says what failed is an error too, see "Lines that tell a failure" |
| Text | `#F4F2E8`, quiet `#B8BDB2` | Text. Quiet for ranges, dates and disabled text |

Three signs that never look alike (start look):

| Sign | Look |
| --- | --- |
| Focus | A closed ring, 4 px, `#F0C46A`. Around a button it starts 4 px outside, so the background shows between button and ring. On a field or a list row it takes the place of the border |
| Main button | Filled with `#F0C46A`, text `#18252B`, without a border of its own. Under the pointer `#F7D994`, pressed `#D9AC52`, both with the same text (contrast 11.4 and 7.4). Disabled it looks like every disabled button |
| Selected row | Fill `#252F2C` and a 4 px bar in `#F0C46A` at the left end. No ring |

A selected row with the focus has fill, bar and ring. When the focus leaves the list, the ring goes and fill and bar stay. An invalid field with the focus has the ring, and its text stays in the error colour. A row under the pointer has the hover fill, and its quiet text turns to `#F4F2E8`.

In the in-run menu the ring is the only use of the accent, as delivered. In the run look the delivered 2 px ring stays: `#D8792B` on plain controls and `#E6DCC8` on controls filled with the accent.

Run look: the colours of `StylePalette`. Dominant is the panel `#191613`, secondary is `#241E19`, accent is `#D8792B`. Accent is only for the bar of a normal notice, the first button of the defeat screen when it goes on with a game, and the focus ring of plain controls. Warnings use `#FFB39E` for text and bar. The only button of a guest on the defeat screen is a plain button.

**Lines that tell a failure (U-192).** They have the error colour on the start screens and in the in-run menu:

- the reason below the list of saves, for a save that cannot be loaded, and a delete that failed
- the reason of a refused, failed or lost join in the feedback line
- the line about the list of LAN sessions while the search for them fails (U-200)
- a profile that cannot be used or kept, and a run that did not start: in the message line, and as title and sentence in the side panel of the run settings (U-201)
- the line in the main menu after the host was lost during a run
- title and reason of the page "The run was not saved", and the line of a setting that was not kept

Everything that somebody chose or that is no fault keeps the usual colour: "Join cancelled…", "The host ended the session.", "Choose a local profile", each end after a defeat, and the line about the last good save on the page of a failed exit. So do these (U-200, U-201):

- "Searching…", "No LAN sessions found…", the number of sessions, and "This session is no longer available…" above the list. The chosen session went away by itself, and nobody tried to join it. After a press of Join the same news is the reason of a failed join and has the error colour
- the line that offers the last save after a run that did not end normally. It is an offer
- the four parts of a wrong value and the sentence below them. The title above them has the error colour
- a host who does not answer, on the page for leaving. He may still answer

Destructive: Delete and Leave without saving use a plain button. The question before them and the safe first focus protect the player. No red button is used.

Calculated contrast:

| Pair | Ratio |
| --- | --- |
| `#F4F2E8` on `#18252B` | 13.98 |
| `#F4F2E8` on `#35433F` | 9.24 |
| `#F0C46A` on `#18252B` / on `#35433F` | 9.57 / 6.32 |
| `#FFB39E` on `#18252B` / on `#35433F` | 9.11 / 6.02 |
| `#B8BDB2` on `#18252B` / on `#35433F` / on `#2F3331` | 8.19 / 5.41 / 6.69 |
| `#18252B` on `#F0C46A` | 9.57 |
| `#E6DCC8` on `#191613` | 13.24 |
| `#FFB39E` on `#191613` | 10.46 |
| `#1A0F06` on `#D8792B` | 6.00 |

The disabled text of the start menu is `#8C918A` on `#2F3331` today, which is 3.99. The start look changes it to `#B8BDB2`. Colour is never the only sign: every state also has a word.

## Copywriting Contract

Rules for every text:

- Short English sentences. No code names, no internal IDs, no em dash.
- The catalog holds the text. Code holds only the key. A missing key fails the catalog test (E-51).
- Each key has a row in `en.json` and in `expanded.json`.
- A key with `{count}` has a form for one. The tool writes plural forms only for the prefixes `count.`, `camp.` and `campaign.` today, so the prefixes `load.`, `target.` and `join.` must be added to it.
- New placeholder types: `run`, `save`, `release`, `hostRelease`, `address`, `session`, `status`, `result` as used in `load.row.facts` are text. `minimum` and `step` are numbers. `hostVersion` is an integer. `result` is an integer in the tool today, so the facts row uses `{status}` and `{outcome}`, both text.
- Minus and Plus have an accessible name, because a sign says nothing to a screen reader. No other control needs one beside its own text.
- A tooltip never repeats the label of its control. This phase adds no tooltip.
- User text (names of runs, players and hosts) is inserted as typed and never read as markup.

### Main menu

| Key | Text |
| --- | --- |
| `menu.main.title` | KingdomZombies |
| `menu.main.profile` | Local profile |
| `menu.main.name` | Display name |
| `menu.main.new-profile` | New profile |
| `menu.main.new-solo` | New solo run |
| `menu.main.new-hosted` | New hosted run |
| `menu.main.load` | Load game |
| `menu.main.join` | Join LAN |
| `menu.main.settings` | Settings |
| `menu.main.quit` | Quit |
| `menu.recovery.text` | "{run}" did not end normally. Its last save is from day {day}. |
| `menu.recovery.load` | Load last save |
| `menu.recovery.dismiss` | Dismiss |
| `menu.settings.title` | Settings |
| `menu.settings.note` | These settings belong to the profile "{name}". |

### Run settings screen

| Key | Text |
| --- | --- |
| `run-settings.title.new-solo` | New solo run |
| `run-settings.title.new-hosted` | New hosted run |
| `run-settings.title.load-solo` | Load solo |
| `run-settings.title.load-hosted` | Load hosted |
| `run-settings.name` | Run name |
| `run-settings.name.default` | {name}'s camp |
| `run-settings.hosted` | Players on your LAN see this name after Start. |
| `run-settings.group.start` | First attack |
| `run-settings.group.day` | Day and night |
| `run-settings.group.zombies` | Zombie numbers |
| `run-settings.start-night` | Zombie start night |
| `run-settings.day-length` | Day length |
| `run-settings.night-length` | Night length |
| `run-settings.stage-days` | Days between stages |
| `run-settings.night-waves` | Night waves |
| `run-settings.retaliation-waves` | Retaliation waves |
| `run-settings.unit.minutes` | min |
| `run-settings.unit.days` | days |
| `run-settings.unit.percent` | % |
| `run-settings.range` | {minimum} to {maximum} |
| `run-settings.changed` | Changed, default {value} |
| `run-settings.decrease` | − |
| `run-settings.increase` | + |
| `run-settings.decrease-name` (accessible name) | Decrease: {name} |
| `run-settings.increase-name` (accessible name) | Increase: {name} |
| `run-settings.reset` | Reset to defaults |
| `run-settings.start` | Start |
| `run-settings.starting` | Starting… |
| `run-settings.back` | Back |
| `run-settings.error.network` | The session could not start. Check your network, then press Start again. |
| `run-settings.error.start` | The world could not be opened. Press Start to try again. |
| `run-settings.help.title` | About this value |
| `run-settings.help.name` | The name of the run in your saves. In a hosted run it is also the session name. |
| `run-settings.help.start-night` | The first night with a night wave. An attacked portal still sends zombies before it. |
| `run-settings.help.day-length` | How long daylight lasts. A longer day gives more time to work before night. |
| `run-settings.help.night-length` | How long each night lasts. |
| `run-settings.help.steps` | Change it in steps of {step} minutes. |
| `run-settings.help.stage-days` | After this many days the waves grow to the next stage. |
| `run-settings.help.night-waves` | The size of the waves that come at night. |
| `run-settings.help.retaliation-waves` | The size of the waves that come after a portal is destroyed. |
| `run-settings.help.counts` | Zombies per portal, by stage: {value} |
| `run-settings.locked.title` | Saved values |
| `run-settings.locked.note` | These values were set when the run started. They cannot be changed. |
| `run-settings.locked.save` | You are loading: {save} |

### Configuration errors

| Key | Text |
| --- | --- |
| `config.error.title` | The run cannot start |
| `config.error.saved-title` | This save cannot start |
| `config.error.input-title` | Check this value |
| `config.error.file` | File |
| `config.error.field` | Field |
| `config.error.value` | Value |
| `config.error.reason` | Reason |
| `config.error.no-value` | missing |
| `config.error.files-note` | Correct the file, then press Start again. |
| `config.reason.whole-range` | Must be a whole number from {minimum} to {maximum}. |
| `config.reason.range` | Must be a number from {minimum} to {maximum}. |
| `config.reason.step` | Must be a multiple of {step}. |
| `config.reason.empty` | A value is needed. |
| `config.reason.number` | Must be a number. |
| `config.reason.name-empty` | Enter a run name. |
| `config.reason.name-long` | This name is too long. Use at most 40 characters. |
| `config.reason.scaled` | A wave would have {value} zombies. The most is {maximum}. |
| `config.reason.missing-file` | The file is missing. |
| `config.reason.empty-file` | The file is empty. |
| `config.reason.format` | The file cannot be read. |
| `config.reason.relation` | Does not fit the value of {field}. |
| `config.reason.unknown` | This name is not known. |
| `config.reason.other` | This value is not allowed. |

The validators must give a reason from this list with its numbers. A field check that has a better exact reason adds a key here with the same style. `config.reason.other` is the last resort and is a defect when a more exact reason exists.

### Load screen

| Key | Text |
| --- | --- |
| `load.title` | Load game |
| `load.runs` | Runs |
| `load.saves` | Saves of "{run}" |
| `load.empty` | No saved runs |
| `load.empty-note` | A run appears here after its first save. |
| `load.reading` | Reading saves… |
| `load.unreadable` | Your saves cannot be read: {reason} |
| `load.run.facts` | Day {day} · {count} saves · {value} |
| `load.run.facts` for one | Day {day} · {count} save · {value} |
| `load.run.facts-unknown` | Day unknown · {count} saves · {value} |
| `load.run.facts-unknown` for one | Day unknown · {count} save · {value} |
| `load.run.unknown` | Unknown run |
| `load.row.facts` | {run} · {outcome} · {status} |
| `load.solo` | Load solo |
| `load.hosted` | Load hosted |
| `load.delete-save` | Delete save |
| `load.delete-run` | Delete run |
| `load.back` | Back |
| `load.status.ok` | Compatible |
| `load.status.damaged` | Damaged |
| `load.status.incompatible` | Incompatible |
| `load.reason.release` | This save is from release {release}. This game cannot load it. |
| `load.reason.damaged` | This save is damaged: {reason} |
| `load.failed` | {save} was not loaded: {reason} |
| `load.delete-save.title` | Delete this save? |
| `load.delete-save.text` | {save} of "{run}" is deleted for good. |
| `load.delete-run.title` | Delete this run? |
| `load.delete-run.text` | "{run}" and its {count} saves are deleted for good. |
| `load.delete-run.text` for one | "{run}" and its {count} save are deleted for good. |
| `load.delete.keep` | Keep |
| `load.delete.failed` | Not deleted: {reason} |

### Saves, exit and save notices

| Key | Text |
| --- | --- |
| `save.label.autosave` | Autosave · Day {day} |
| `save.label.manual` | Manual save · Day {day} |
| `save.label.manual-night` | Manual save · Day {day} night |
| `save.label.exit` | Exit save · Day {day} |
| `save.label.exit-night` | Exit save · Day {day} night |
| `save.label.unknown` | Damaged save |
| `save.outcome.progress` | In progress |
| `save.outcome.victory` | Victory |
| `save.outcome.unknown` | Result unknown |
| `save.action` | Save game |
| `save.saving` (exists) | Saving… |
| `save.busy` | Saving in progress. Try again in a moment. |
| `save.done` | Saved |
| `save.auto-done` | Autosaved |
| `save.failed` | Not saved: {reason} |
| `save.auto-failed` | Autosave failed: {reason} |
| `save.failed-short` | Not saved |
| `save.auto-failed-short` | Autosave failed |
| `save.dismiss` | Dismiss |
| `save.retry` (exists) | Retry save |
| `save.reason.space` | The disk is full. |
| `save.reason.access` | The save folder cannot be written. |
| `save.reason.write` | The file could not be written. |
| `save.reason.read` | The file cannot be opened. |
| `save.reason.cut` | The file is incomplete. |
| `save.reason.empty` | The file is empty. |
| `save.reason.changed` | The content of the file is wrong. |
| `save.reason.unknown-content` | It needs content that this game does not have. |
| `save.reason.gone` | The file no longer exists. |
| `save.reason.delete` | The file is in use or protected. |
| `exit.saving.title` | Saving the run… |
| `exit.saving.note` | The game goes on until the save is done. |
| `exit.failed.title` | The run was not saved |
| `exit.failed.last` | Last good save: {save} |
| `exit.failed.none` | This run has no save. |
| `exit.leave-unsaved` | Leave without saving |
| `session.return` (exists) | Return to play |

The ID of unknown content goes to the log and never to a screen.

### In-run menu

| Key | Text |
| --- | --- |
| `menu.run.address` | Address for manual join: {address} |
| `menu.leave.solo.title` | Leave this run? |
| `menu.leave.solo.note` | The run is saved first. |
| `menu.leave.host.title` | End this session? |
| `menu.leave.host.note` | The run is saved first. Then the session ends for every player. |
| `menu.leave.guest.title` | Leave this session? |
| `menu.leave.guest.note` | The others keep playing. Your survivor returns to camp work with its belongings. |
| `menu.leave.waiting.note` | The host does not answer right now. Your part in the session ends. |
| `menu.leave.solo.confirm` | Save and leave |
| `menu.leave.host.confirm` | Save and end session |
| `menu.leave.guest.confirm` | Leave the session |
| `menu.quit.title` | Quit the game? |
| `menu.quit.confirm-save` | Save and quit |
| `menu.quit.confirm` | Quit game |
| `menu.sound.note` (replaces "The volumes are saved on this computer.") | The volumes belong to the profile "{name}". |

All other texts of the in-run menu move into the catalog unchanged, under `menu.run.`, `menu.sound.` and `menu.controls.`.

### LAN sessions and joining

| Key | Text |
| --- | --- |
| `lan.players` | {current}/{maximum} players |
| `lan.progress` | In progress |
| `lan.state.open` | Can join |
| `lan.state.full` | Full |
| `lan.state.ended` | The camp has fallen |
| `lan.state.protocol` | Incompatible: host has network version {hostVersion} |
| `lan.state.release` | Incompatible: host has release {hostRelease} |
| `lan.state.content` | Incompatible: other game content |
| `lan.address.empty` | Enter a host address first. |
| `lan.address.invalid` | This is not a valid address. Example: 192.168.1.20 |
| `join.title` | Joining |
| `join.connecting` | Connecting |
| `join.receiving` | Receiving the world |
| `join.ready` | Ready |
| `join.wait` | This can take up to {count} seconds. |
| `join.wait` for one | This can take up to {count} second. |
| `join.cancel` | Cancel |
| `join.refused.full` | This session is full. |
| `join.refused.protocol` | The host has network version {hostVersion}, you have {version}. Use the same game build as the host. |
| `join.refused.release` | The host has game release {hostRelease}, you have {release}. Use the same game build as the host. |
| `join.refused.content` | The host has different game content. Use the same game build as the host. |
| `join.refused.connected` | This profile is still connected to the session. Try again in a few seconds, or choose another profile. |
| `join.refused.ended` | The camp has fallen. Only the host can start a new run. |
| `join.timeout` | The host did not answer within {count} seconds. Check the address and try again. |
| `join.timeout` for one | The host did not answer within {count} second. Check the address and try again. |
| `join.closed` | This attempt has ended. Join again. |
| `join.gone` | This session is no longer available. Refresh the list or enter a host address. |
| `join.network` | The LAN connection is not available. Check your network and try again. |
| `join.host-lost` | The connection to the host was lost. |
| `join.host-ended` | The host ended the session. |

`{count}` in `join.wait` and `join.timeout` is the join limit of the session file. `lan.players` reads its limit from the same file.

### Notices for players

| Key | Text |
| --- | --- |
| `notice.joined` | {name} joined |
| `notice.left` | {name} left |
| `notice.lost` | {name} lost connection |
| `notice.host-silent` | The host does not answer. Waiting… |
| `notice.world-stopped` (U-138) | The world has stopped. Load an earlier save. |
| `entry.back` | You are back as {name}. |
| `entry.control` | You now control {name}. |
| `entry.control-dead` | You now control {name}. Your old survivor is dead. |
| `entry.control-taken` | You now control {name}. Another player has your old survivor. |
| `entry.spectate` | No free survivor. You are spectating. |

`{name}` of an entry notice is the shown name of the survivor, for example "Survivor 7", never its internal ID.

### Name label in the world

| Key | Text |
| --- | --- |
| `campaign.map.you` (exists) | P{slot} · You |
| `campaign.map.player` (exists) | P{slot} · {name} |

### Spectator card without a survivor

| Key | Text |
| --- | --- |
| `spectator.waiting` (text exists in code) | Waiting for a survivor |
| `spectator.waiting-note` | You get the next free survivor. |

### Target selector

| Key | Text |
| --- | --- |
| `target.title` | Choose what to use |
| `target.camp` | Main building |
| `target.nearby` | People and items nearby ({count}) |
| `target.nearby` for one | People and items nearby ({count}) |
| `target.hint` | {count} things in reach (E). |
| `target.hint` for one | {count} thing in reach (E). |

The key in `target.hint` follows the binding of Interact, as in the delivered `camp.hint.main`.

Rally rows use the delivered `campaign.rally.*` offers, and site rows use `camp.site.name`.

### Defeat screen

| Key | Text |
| --- | --- |
| `outcome.new`, `outcome.load`, `outcome.main-menu` (exist) | New run, Load save, Main menu |
| `campaign.defeat.next` (changed) | Load a save, start a new run or return to the main menu. |
| `campaign.defeat.host-note` (changed) | Each choice ends this session for every player. |

### Main actions and required copy

| Element | Copy |
| --- | --- |
| Main action of the phase | **Start** on the run settings screen, **Load solo** and **Load hosted** on the Load screen, **Save game** in a run |
| Empty state | "No saved runs" with "A run appears here after its first save." |
| Error state | The four-part configuration error, "Not saved: …", "… was not loaded: …" |
| Destructive actions | Delete save and Delete run: a question with **Keep** in focus. Leave without saving: only offered after a failed exit save, never in focus |

### Texts that move into the catalog (R24)

These move unchanged:

| Texts in code today | Prefix |
| --- | --- |
| `FoundationMenu`, `FoundationBrowser` | `menu.main.`, `lan.` |
| `LocalProfileService`: empty name, profile not loaded, profile not saved, the default name "Player N" | `menu.profile.`. The default is read once, when a profile is made. After that it is the name of the player and never changes |
| `LanDiscoveryService`: discovery unavailable | `lan.unavailable` |
| `FoundationCoordinator`: stash in or out of reach, rest safe or unsafe | `hud.` |
| `RunMenuCopy` | `menu.` |
| `ControlCopy` | `controls.` |
| HUD, player roster, world hint, blocked action notices | `hud.` |
| Inventory window | `inventory.` |
| Spectator card | `spectator.` |

Names of keys and mouse buttons that come from the system stay outside the catalog. The names for mouse buttons in `ControlCopy` go in.

These get new words:

| Text in code today | Place | Key |
| --- | --- | --- |
| Could not host a session. … | `FoundationRoot` | `run-settings.error.network` |
| Could not start the scene. … | `FoundationRoot` | `run-settings.error.start` |
| Enter a valid host address, … | `FoundationRoot` | `lan.address.empty`, `lan.address.invalid` |
| Connecting to … | `FoundationRoot` | `join.connecting` |
| LAN connection is unavailable. … | `FoundationRoot` | `join.network` |
| Connection lost: … | `FoundationConnectionLifetime`, `FoundationCopy` | `join.host-lost` |
| Join timed out after 30 seconds. … | `FoundationConnectionLifetime`, `FoundationCopy` | `join.timeout` |
| This admission attempt is closed. … | `FoundationConnectionLifetime` | `join.closed` |
| Duplicate active connection attempt. / This connection's admission window is closed. … | `FoundationHostAdmission` | `join.closed` |
| Duplicate profile … | `FoundationHostAdmission`, `FoundationCopy` | `join.refused.connected` |
| Full: … / Ended: … | `FoundationHostAdmission`, `FoundationCopy` | `join.refused.full`, `join.refused.ended` |
| The selected session is no longer available. … | `FoundationHostAdmission`, `FoundationGuestReplica` | `join.gone` |
| Incompatible … | `FoundationCoordinator`, `FoundationCopy` | `join.refused.protocol`, `.release`, `.content` |
| The host ended the session. … | `FoundationGuestReplica`, `FoundationCopy` | `join.host-ended` |

The host sends a reason code, not a text. The screen of the guest chooses the key.

### Space for text

Widths are calculated, in px, with the normal catalog.

| Slot | Width | Size | Longest normal text | Its width |
| --- | --- | --- | --- | --- |
| Main menu button | 280 of 312 | 24 | New hosted run | about 170 |
| Settings row label | 224 | 20 | Days between stages | 191 |
| Settings field | 72 of 104 | 24 | 29.5 | 47 |
| Range column | 224 | 16 | Changed, default 100 % | about 170 |
| LAN row state | 320 | 16 | Incompatible: host has network version 12 | 299 |
| Waiting note on the spectator card | 370 | 16 | You get the next free survivor. | 213 |
| Save label | 520 | 20 | Manual save · Day 1000 night | about 266 |
| Save date | 136 | 16 | 2026-12-28 14:05 | 126 |
| Load footer button | 144 of 176 | 20 | Delete save | about 106 |
| In-run menu button | 408 of 440 | 20 | Leave without saving | 225 in the pixel font |
| Notice in play | 244 of 272 | 16 | Autosave failed: The save folder cannot be written. | two lines of a text of 359 |
| Failure in the lower band, with Dismiss | 471 of 800 | 16 | The same text | 359 |
| Lost connection in the lower band | 240 or more | 16 | "lost connection" without the name | 111 |
| Selector row | 288 of 320 | 16 | People and items nearby (12) | 210 |
| Name label in the world | 224 of 240 | 16 | P4 · Survivorname | 132 |
| Defeat button | 136 of 168 | 20 | Main menu | about 100 |

Rules for longer text, which the expanded catalog needs (its texts are more than twice as long):

- Every label wraps. Two texts may be cut with an ellipsis: a player name in the name label of the world, and a player name in a notice over a full screen or the map.
- A button grows in height. Buttons side by side stack when one of them needs more than two lines.
- The area below the title of a screen scrolls when it does not fit. The title and the footer stay.
- A run or session name of 40 Chinese characters is about 800 px at 20 px and 960 px at 24 px. It wraps in its row and the row grows (E-30). That is three lines in the run list and two lines in the LAN list.
- Names with characters outside the main font are readable everywhere, because this phase repairs them (U-08). No surface here needs a fallback of its own.
- The run name field shows one line and scrolls inside when a name is wider than the field.

## Layout and Interaction

### Bands at 1280×720

| Band | Area |
| --- | --- |
| Main menu | x 320 to 960, y 24 to 696 |
| Run settings, Load, LAN sessions | x 80 to 1200, y 24 to 696 |
| In-run menu card | centred, 520 wide, about 760 on the Controls page (680 of content, x 260 to 1020), never higher than 640. There the notice stack covers the right frame and padding of the card, never its content, which ends at x 980 |
| Notice stack in play | x 984 to 1256, from y 12 or below the player roster |
| Notices over the inventory and the camp window | x 456 to 1256, y 692 to 716 |
| Entry notice in play and on the map | x 424 to 856, y 141 to 183 |
| Entry notice over the inventory and the camp window | x from 456, y 692 to 716, as wide as its text. Other notices get the rest of the band to its right |
| Target selector | x 200 to 520, or x 656 to 976 when the survivor stands left of the middle. Bottom at y 596, grows up (U-38) |
| Defeat card | x 344 to 936, centred in height |

At 1920×1080 the view is scaled by 1.5, because the project stretches the canvas. The layout is the same. A window with another shape gives more room, and centred surfaces stay centred.

### Visual anchors

| Surface | Seen first | Then |
| --- | --- | --- |
| Main menu | **New solo run**, the only filled button | The recovery line when there is one, then the other buttons |
| Run settings, new run | The six values | **Start**, then the side panel |
| Run settings with an error | The side panel with its title in the error colour | The row with the error border |
| Run settings, locked | The name of the save in the side panel | The values, then **Start** |
| Load screen | The selected save with its bar | **Load solo**, then the run list |
| Load screen, empty | "No saved runs" | **Back** |
| Delete question | The title with what is deleted | **Keep** |
| In-run menu | Title and **Resume** | Save game with its state line |
| Failed exit save | "The run was not saved" and the reason | **Retry save** |
| Join loading | The session name | The status, then **Cancel** |
| Notices | The world, then the notice with a warning bar | Other notices |
| Target selector | The first row with its ring | The other rows |
| Defeat | "The camp has fallen" | Causes, then **New run** |

### Main menu (UA-1, UA-2)

Column of 640 px at x 320. Positions are absolute.

| Element | x, y, width, height |
| --- | --- |
| Title, 32 px | 320, 24, 640, 48 |
| "Local profile" and its list | 320, 80, 640, 24 and 320, 104, 640, 48. When a long name widens the list, the label still begins at its left edge (U-208) |
| "Display name" and its field | 320, 160, 640, 24 and 320, 184, 480, 48 |
| New profile | 816, 184, 144, 48, text 20 px |
| **New solo run** / New hosted run | 320, 264, 312, 48 / 648, 264, 312, 48 |
| Load game / Join LAN | 320, 328 / 648, 328 |
| Settings / Quit | 320, 392 / 648, 392 |
| Recovery line, only when there is one | 320, 464, 640, 128 |
| Message line, 16 px, wraps | 320, 608, 640, 88 |

- **New solo run** is the main button and gets the focus. Tab goes through the rows from left to right, then the recovery buttons, then back to the profile list. Arrow keys move inside the two columns.
- New solo run and New hosted run open the run settings screen. Load game opens the Load screen, also with no saves. Join LAN opens the LAN sessions screen, which holds the list and the manual address.
- Settings opens the card of the in-run menu with **Sound**, **Controls** and **Back**. Escape goes back one page, then closes the card. **Sound** has the focus when the card opens. After the Sound or the Controls page the focus is on the button of that page. After the card it is on Settings.
- **Return to this menu.** The focus goes to the button that opened the screen: New solo run, New hosted run, Load game, Join LAN or Load last save. After a run, a defeat or a lost host it goes to New solo run.
- Quit closes the game without a question, as today. Escape does nothing here.
- Sound and Controls belong to the active profile (U-14). The Settings page names that profile, because it can be changed on this screen. Choosing another profile applies its sound and keys at once.
- Without a chosen profile, all entries except Quit are disabled and the message line reads "Choose a local profile". Settings is disabled too, because there is no profile the settings could belong to. The profile list has the focus. After a choice the focus stays there.
- The message line shows the reason after a lost host, an ended session or a refused start. It shows a message once. The next button press or the next screen clears it.

**Recovery line (D-16).** A box in `#35433F` with a 4 px accent bar at the left. The text takes up to two lines. Below it stand **Load last save** (240×48) and **Dismiss** (144×48).

- It shows when a run of this profile was open and was not closed by Leave, Quit or a defeat, and it has a save that can be loaded.
- Load last save opens the locked run settings screen with the newest loadable save, in the mode the run had. Back returns to the main menu and the line is still there.
- The line goes away after Start of that run, after Dismiss, after the last loadable save of the run is deleted, and after another run is started. A run that was never saved shows nothing (E-36).
- It never takes the first focus and it plays no sound.

### Run settings screen (UA-3 to UA-9)

| Element | x, y, width, height |
| --- | --- |
| Title, 32 px | 80, 24, 1120, 48 |
| "Run name" | 80, 80, 736, 24 |
| Name field | 80, 104, 736, 48 |
| Hosted note, only when hosted | 832, 104, 368, 48 |
| Values, scrolls when needed | 80, 168, 736, 464 |
| Side panel | 832, 168, 368, 464 |
| **Start** | 80, 648, 240, 48 |
| Reset to defaults | 336, 648, 240, 48 |
| Back | 1056, 648, 144, 48 |

The values area holds three headings of 32 px and six rows of 56 px, with 8 px between the groups. That is 448 px and fits without scrolling.

One row, x inside the values area:

| Part | x, width | Content |
| --- | --- | --- |
| Label, 20 px | 0, 224 | Name of the value |
| Minus | 232, 48 | One step down |
| Field, right-aligned digits | 288, 104 | The value |
| Plus | 400, 48 | One step up |
| Unit, 16 px | 456, 48 | min, days, % or nothing |
| Range, 16 px | 512, 224 | First line: "1 to 30". Second line only for a changed row: "Changed, default 10" in the accent colour |

Values, ranges and steps:

| Row | Range | Step | Shipped default | Written to |
| --- | --- | --- | --- | --- |
| Zombie start night | 1 to 30 | 1 | 2 | `firstScheduledNight`, and `openingWaveFreeDays` as one less |
| Day length | 1 to 30 min | 0.5 | 10 | `daylightSeconds` |
| Night length | 2 to 30 min | 0.5 | 5 | `nightSeconds` |
| Days between stages | 1 to 30 days | 1 | 3 | `escalationIntervalDays`, `intervalDays` and the `days` of every stage |
| Night waves | 10 to 200 % | 10 | 100 | `regularPerPortal` of every stage |
| Retaliation waves | 10 to 200 % | 10 | 100 | `retaliationPerPortal` of every stage |

- **Where the ranges live.** Smallest value, largest value and step of all six rows come from `session-save.json`, section `hostSettings` (U-04). The table shows the shipped values. The screen, its checks and its texts read them from there and hold no number of their own.
- **Checked against the validators.** The start night accepts 1 to 1001 in the file, the interval 1 to 1000 and a count 1 to 1000. Day and night get a limit of their own of 1800 s, which is 30 minutes. The general limit of 600 s stays for all other durations. Every range here lies inside those limits. The evening lead of 45 s is shorter than the shortest day of 60 s. The shortest night of 120 s is longer than the 90 s in which a night wave is released.
- **Day and night** can be made shorter or longer than the shipped 10 and 5 minutes.
- **Two digits.** The widest typed value on the grid is "29.5". It fits the field. "Changed, default 10" and "2 to 30" fit the range column.
- **Rounding.** The scaled count is `(count × percent + 50) / 100` in whole numbers, so a half rounds up. A count of at least one stays at least one. The shipped counts give:

| Percent | Night waves, stages 1 to 5 | Retaliation, stages 1 to 5 |
| --- | --- | --- |
| 10 | 1, 1, 2, 4, 5 | 1, 1, 2, 2, 3 |
| 100 | 6, 12, 24, 40, 50 | 6, 10, 16, 24, 32 |
| 200 | 12, 24, 48, 80, 100 | 12, 20, 32, 48, 64 |

- The percentage counts from the file values. 100 % is always "as in the file". The help panel shows the resulting counts and follows each change at once.
- With an edited file a scaled count can pass 1000. Then the error names the screen control, its percentage and `config.reason.scaled`.
- A file value outside the screen range or between two steps is shown and is accepted while the host does not touch it. Minutes show at most two decimals, and the run stores the exact seconds of the file. One step goes to the next value on the grid and inside the range.

**Typing.**

- A field takes digits and, for minutes, one "." or ",". Up and Down in a field work like Plus and Minus. The wheel only scrolls.
- Percentages accept any whole number in the range when typed. Minutes must fit the half-minute step.
- The screen checks after each change. It never corrects a typed value by itself. A wrong value gets the error border, and Start is disabled.
- Minus is disabled at the lowest value and Plus at the highest. Holding a button repeats after 400 ms, then every 100 ms.
- Enter in a field confirms it and moves the focus to the next field, after the last one to Start. It never starts the run.

**Name.** Spaces at both ends are removed. 1 to 40 characters are allowed, counted as a player sees them. The field accepts a longer text and shows the reason, so nothing the host typed disappears. The default is the display name of the profile with "'s camp". If that is longer than 40 characters, the profile name is shortened to fit.

**Side panel.** One panel with three uses, strongest first:

1. A configuration error of a file, or a failed start.
2. The first wrong value on the screen, from top to bottom.
3. Help for the focused row, with the zombie counts for the two percentages and the step for day and night.

**Four-part error (R10).** Title in the error colour, then four lines: File, Field, Value, Reason. The words stand in a column of 72 px, the values beside them wrap in 248 px. A file error adds "Correct the file, then press Start again."

| Case | File | Field | Value |
| --- | --- | --- | --- |
| Start night, day, night, stage days typed | `time.json` | Label of the row | As typed |
| Percentage typed or scaled too high | `zombie-progression.json` | Label of the row | As typed, with % |
| Run name | not shown, only the reason | Run name | not shown |
| Broken field in a file | Name of the file | Path of the field in the file | As in the file, or "missing" |
| Missing, empty or unreadable file | Name of the file | not shown | not shown |

- **A failed start without a wrong value.** The side panel shows "The run cannot start" and one sentence, both in the error colour, instead of the four lines: `run-settings.error.network` when the session could not be opened on the network, `run-settings.error.start` in every other case. The values stay, Start is enabled again and has the focus. No session is visible on the LAN.
- A broken `hostSettings` section is a file error too, with `session-save.json` as the file. A range that goes past the limits of its field is such an error.
- The file is shown by its name without a folder.
- The screen reads the files when it opens and shows an error at once. Start stays enabled for a file error, reads the files again and either starts or shows the current error. So the host can correct a file without leaving the screen.
- A row whose file value cannot be read is empty and disabled. It does not count as an empty field. After a good read it fills itself.
- No wrong value is replaced by a built-in value.
- A changed value on the screen survives a new read of the files.

**Buttons.**

- Reset to defaults sets the six values back to the file. It leaves the name alone. It is disabled when nothing is changed.
- Start shows "Starting…" and the whole screen is disabled until the run opens. An error enables it again.
- A hosted session becomes visible on the LAN only when Start has succeeded.
- Back and Escape return to the screen that opened this one, with the focus on the button that opened it. Changes are dropped without a question. After a defeat they return to the main menu.

**Focus.** A new run starts with the focus on Start, so Enter starts with the defaults. Tab goes name, six fields, Start, Reset, Back. Minus and Plus are for the mouse and are not Tab stops. Their accessible names are "Decrease" and "Increase" with the name of the row.

**Locked form on load (D-10).**

- The title is "Load solo" or "Load hosted". The name and the six values are plain text in the same places. There are no fields, no Minus and Plus, no range, no "Changed" and no Reset.
- The side panel shows "Saved values", the note and the name of the save.
- Start has the focus. Tab goes Start, Back.
- A failed load returns to the Load screen with the save selected, the focus on the save list and `load.failed` with the reason (R6). It returns to the main menu when the recovery line opened the form, with the same text in the message line.
- A wrong value in the stored configuration shows the four parts here with the title "This save cannot start".

### Load screen (UA-10 to UA-13)

| Element | x, y, width, height |
| --- | --- |
| Title, 32 px | 80, 24, 1120, 48 |
| "Runs", 24 px | 80, 80, 400, 32 |
| Run list, scrolls | 80, 120, 400, 512 |
| "Saves of …", 24 px, at most two lines | 496, 80, 704, 32 |
| Save list, scrolls | 496, 120, 704, 448 |
| Reason or message, 16 px | 496, 576, 704, 56 |
| Delete run | 80, 648, 192, 48 |
| **Load solo** | 496, 648, 176, 48 |
| Load hosted | 688, 648, 176, 48 |
| Delete save | 880, 648, 176, 48 |
| Back | 1072, 648, 128, 48 |

A second line of the heading pushes the save list down by 28 px and makes it shorter.

**Run row**, at least 64 px high: the run name at 20 px, which wraps and is shown whole, then "Day 5 · 3 saves · 2026-12-28 14:05" at 16 px in the quiet colour. Day and time are those of the newest save. The day comes from the newest save whose day can be read. When none can be read, the row shows `load.run.facts-unknown`. Two runs with the same name are two rows, told apart by day, count and time.

**Save row**, at least 64 px high, with the six facts of D-09:

| Line | Left | Right |
| --- | --- | --- |
| 1 | Kind and day at 20 px: "Autosave · Day 4" | Date and time at 16 px |
| 2 | Run name · result · compatibility at 16 px, wraps | |

- Date and time are local, written as `2026-12-28 14:05`.
- Runs are ordered by their newest save, newest first. Saves are newest first, and equal times by sequence (E-11).
- A list keeps its order while the screen is open. Only a delete changes it.

| Save | Look | Actions |
| --- | --- | --- |
| Good | Normal | Load solo, Load hosted, Delete save |
| Damaged | Line 2 in the error colour with "Damaged". Label and facts that can be read are shown, others use the "unknown" texts. The time of the file is used when the save has none | Delete save only. The reason area shows `load.reason.damaged` |
| Other major release | Line 2 in the error colour with "Incompatible" | Delete save only. The reason area shows `load.reason.release` |

A damaged file whose run cannot be read stands under "Unknown run". One bad file never hides the others (E-13).

**States of the screen.**

| State | Shown |
| --- | --- |
| Reading, after 200 ms | "Reading saves…" in the place of the run list. Back works |
| Empty | "No saved runs" at 24 px and the note at 16 px, centred over both panes. Load and Delete are disabled. The focus is on Back |
| Folder cannot be read | `load.unreadable` in the same place. Load and Delete are disabled. The focus is on Back |
| Load failed | The reason area shows `load.failed` until another row is selected. The files are unchanged |

**Keyboard.** The newest run and its newest save are selected when the screen opens, and the save list has the focus. Up and Down select. Left goes to the runs, Right to the saves. Enter on a save moves the focus to Load solo. Delete opens the question for the focused list. Tab goes run list, save list, Load solo, Load hosted, Delete save, Delete run, Back. Escape goes back.

**Mouse.** A click selects a row. A double click does nothing more, so nobody starts a run by accident. The wheel scrolls the pane under the pointer.

**Load solo and Load hosted** open the locked run settings screen.

**Delete.** A card of 560 px in the middle over a dark cover: title 24 px, text 16 px, then **Keep** and **Delete save** or **Delete run**, each 248×48 with 16 px between them. Keep has the focus. Escape is Keep. The question holds all input.

- After a delete the next older row is selected, else the next newer one. When the last save of a run is gone, the run goes too. When the last run is gone, the empty state shows.
- A file that is already gone removes its row without an error (E-12).
- After a delete, after Keep and after a failure the focus is on the list that had it. When that list is empty, it is on Back.
- When a delete fails, the row stays and the reason area shows `load.delete.failed`. When a run can be deleted only in part, the rows that are left stay.

**Opened from.** Main menu and defeat screen. Back always goes to the main menu. A return from the run settings screen puts the focus on Load solo or Load hosted.

### In-run menu with Save (UA-14, UA-15)

The card, its theme and its rules stay. The main page gets one entry and the host gets two lines.

| Role | Entries in order |
| --- | --- |
| Solo, Host | Resume, **Save game**, Sound, Controls, Leave to main menu, Quit game |
| Guest, waiting guest | Resume, Sound, Controls, Leave to main menu, Quit game |

- For the host the note of the main page is replaced by two lines, 4 px apart: the session name and `menu.run.address`. With several addresses at most two are shown, separated by a comma. That line is at most 426 px wide and fits the 440 px. A guest does not see the address.
- A line of 16 px under Save game shows the state of the save. It is empty at first. Its height for one line is always reserved, so no button moves. No text of the normal catalog needs a second line.

**Height of the main page**, calculated from `RunMenuPanel.cs` with the metrics of its fonts:

| Part | Solo | Host |
| --- | --- | --- |
| Frame and padding | 60 | 60 |
| Title | 27 | 27 |
| Note, or name and address | 18 | 40 |
| Gap | 2 | 2 |
| Six buttons with five gaps of 12 | 348 | 348 |
| State of the save, one line and its gap | 30 | 30 |
| Keys | 18 | 18 |
| Four gaps of 14 | 56 | 56 |
| **Sum** | **559** | **581** |
| With a failure of two lines | 582 | 604 |
| And a session name of two lines | not shown | 627 |

- **Limit.** The card is never higher than 640 px, so it stands between y 40 and y 680. What needs more scrolls: the buttons and the state line, as one area. Title, name, address and keys stay. The button with the focus is always in view. The other pages follow the same rule.
- The Controls page fills the window up to a margin of 16 px today, so it reaches y 16. That margin becomes 40 px, and its list scrolls a little earlier.

| Event | Line under Save game |
| --- | --- |
| Save runs | "Saving…" |
| Done | "Saved" until the menu closes |
| Failed | "Not saved: …" in the error colour |
| An autosave failed, now or earlier and not dismissed | "Autosave failed: …" in the error colour. Saving by hand replaces it |
| An autosave runs or is done | "Saving…", then "Autosaved" |
| Save pressed while a save runs | "Saving in progress. Try again in a moment." for 3 s, then "Saving…" again if it still runs |

- Save game stays enabled while a save runs. The press is refused as E-03 says. The menu stays open and the focus stays on the button.
- Two saves one after the other give two saves (E-02).
- A host who spectates can save too.
- The note of the Sound page names the profile the volumes belong to. The Controls page has no such line, because its note tells what to press and only one profile is active in a run.
- The clock plate is drawn above the dark cover of this menu, so the night warning can be read. The plate ends at y 32 and the card starts at y 40 or lower, on every page.

**Leave and quit.** The question page stays, with new texts, and **Keep playing** has the focus. The confirm button starts the exit save.

| Step | Shown | Input |
| --- | --- | --- |
| Question | Title, note, Keep playing, confirm button | Escape goes back |
| Saving | "Saving the run…" and its note, no buttons | All input is held, Escape does nothing |
| Done | The run closes. Leave opens the main menu, Quit closes the game | |
| Failed | "The run was not saved", the reason, the last good save | Three buttons |

Buttons after a failure, in order: **Retry save** (focus), **Return to play**, **Leave without saving**.

- Retry shows the saving step again and can be used any number of times (E-07).
- The three buttons take no click for the first 500 ms, so quick clicks on the button before them choose nothing (U-162). The keyboard does not wait.
- Return to play closes the menu. Escape does the same.
- Leave without saving goes on with what the player wanted: main menu or quit. It asks nothing more.
- Guests stay connected until the save has succeeded or the host chose to leave without saving (E-08).
- When another save is running, the exit save waits for it. The page shows the saving step.
- **The camp falls while the exit save is written (U-15).** The page closes and the defeat screen shows. The save goes on to its end. It holds a moment before the defeat and is a normal exit save, so the Load screen lists it. If it fails, no message shows and the earlier saves are unchanged. The game does not leave or quit by itself. The defeat screen decides what comes next, and its buttons wait until the file is finished.
- **The camp falls on the question page or with the three choices open.** The page closes and the defeat screen shows. No new save starts, because a defeat writes none (D-08).
- **Closing the window** during a run of a solo player or host opens the saving step at once, without the question. On the defeat screen it closes the game without a save.
- **A second close request** never counts as an answer. While saving it does nothing. With the three choices open they stay, and the focus does not move.
- **A guest who closes the window** is not asked. The game sends the goodbye first and then closes, so the others read "… left" and not "… lost connection". In the menus the window closes at once. During a join it cancels the join first.
- A guest is never asked about saves. Leave returns to the main menu at once after the question.

### Notice stack (UA-16, UA-17, UA-24)

Save notices and session notices share one set of places. They are drawn above the in-run menu and below the defeat screen. In play each notice is a `StyleDecor.Notice`, 272 px wide and 36 px high, and grows down with its text.

**Place.**

| Open | Place | Form |
| --- | --- | --- |
| Play or in-run menu, solo | x 984 to 1256, from y 12 down | Stack |
| Play or in-run menu, LAN | Same x, from 12 px below the player roster (about y 182 with four players) | Stack |
| Construction site panel | x 528 to 800, from y 184 down. Below the victory card when that is open | Stack |
| Inventory or camp window | The lower band: x 456 to 1256, y 692 to 716 | Row |
| Expanded map | x 616 to 1248, y 592 to 628, below the note of the map | Row |
| Defeat screen | Not shown. A notice that was open is dropped, and what happens meanwhile is not shown later | |

**The lower band.** It is the free strip below the drop field and the clock. In a higher window it keeps its distance to the bottom row. The entry notice has the left end, because it is short and stands for 4 s only. The others start 16 px to its right. Beside them it leaves at least 240 px, which is the room of a lost connection, and a longer sentence ends with an ellipsis. The shipped sentences are shorter.

| Neighbour | Area | Distance to the band |
| --- | --- | --- |
| Key hints, and the drop field "Drop on the ground" during a drag | x 318 to 950, y 654 to 688 | 4 px |
| Clock, one line | x 966 to 1256, y 662 to 686 | 6 px |
| Alarm sign | x 318 to about 426, y 690 to 712 | 30 px at its side |
| Quick slots | up to x 294 | at its side |

- So the band covers no control, no drop target and no text, also during a drag. Nothing has to hide or move.
- With a longer text of the alarm sign the band starts 16 px right of it. With a clock of more than one line the band ends at x 948.
- A notice here is one line of 16 px in a box of 24 px. Boxes stand side by side with 16 px between them. Session notices start at the left end, a save notice stands at the right end.
- **Dismiss** is 80×24 at the right end of the failure. It works only when the button was pressed and released on it. An item released over a notice goes back to its place, like over every other spot without a target.
- On the map the same rules hold, with boxes of 36 px.
- In both rows a failure shows its reason when the whole text fits. When it does not fit, `save.failed-short` or `save.auto-failed-short` shows with Dismiss. The reason then stands in the in-run menu and in the stack after the screen closes.

No place covers the vitals, the clock, the roster, the alarm sign, the drop field, a tab, a Close button or the action row. When the panel changes, the notices move at once.

**Which notices show.** From most to least important:

1. "… lost connection"
2. "The host does not answer. Waiting…"
3. "The world has stopped. Load an earlier save."
4. A failed save
5. "Saving…", "Saved", "Autosaved"
6. "… joined", "… left"

- **"… lost connection" always gets a place first**, in every row of the table above. No other notice can keep it away or remove it.
- Its 6 s count only while it is on the screen. When the text is so long that not all of them fit, they take turns, and each has its full time.
- A session has at most three guests, so there are at most three at once. In the lower band each gets at least 240 px, which is 752 of 800 px for three. On the map each gets at least 200 px, which is 632 of 632 px. The name is cut with an ellipsis there, the words "lost connection" never.
- A stack holds three notices, and a failed save beside them as a fourth. A row holds what fits.
- A failed save that finds no place waits and comes back. That is not a dismissal, so D-11 holds. In its short form it fits beside two lost connections in the lower band and beside one on the map.
- Notices of the last two kinds are not kept for later when their time is over.

**Content.**

| Notice | Who | Time | Bar |
| --- | --- | --- | --- |
| "Saving…" | Host | Until the result, at least 500 ms | Accent |
| "Saved", "Autosaved" | Host | 3 s, in the place of "Saving…" | Accent |
| "Not saved: …", "Autosave failed: …" | Host | Until dismissed | Warning |
| "… joined", "… left" | Everyone in the session except the player it names | 4 s | Accent |
| "… lost connection" | Everyone except the player it names | 6 s on the screen | Warning |
| "The host does not answer. Waiting…" | Guest | While the host is silent | Warning |
| "The world has stopped. Load an earlier save." | Host, also in a solo run | From two seconds without a good step of the run until the next good one | Warning |

- A failure has a **Dismiss** button, 16 px: 96×36 below its text in a stack, 80×36 at the right end on the map, 80×24 in the lower band. Only this button takes the mouse. The rest of every notice lets clicks through.
- With the keyboard the host opens the in-run menu. It shows the same failure under Save game. Closing the menu dismisses the notice.
- **Only one result of saving is true (U-193).** A new failure takes each older "Saving…", "Saved" and "Autosaved" and each older failure away at once, also one that waits for its turn. What happens after the failure stands beside it.
- A later good save removes a failure notice of the same kind. A good save of the other kind stands beside the failure, because the failure stays true for its own kind.
- The same good result stands once. "Saved" and "Autosaved" may stand together, because both are true.
- A manual save from the in-run menu shows its result in the menu and in the stack.
- The exit save shows no notice, because its page tells the result. While it runs and while its page tells a failure, no older good result stands either. An older failure stays.
- A guest sees nothing about saves.
- The silent-host notice replaces the text "Waiting for host…" of the player roster. The roster has no line for it any more. While the roster is empty the stack starts at y 12.
- When a returning player replaces a silent connection, the others read "… lost connection" and then "… joined".
- A player who comes back after a lost connection gives "… joined" again.
- The whole name stands in the notice in play, where it wraps.
- Notices make no sound of their own.

### Joining (UA-18)

**LAN sessions screen.** Position, title, list, address field and buttons stay. Changes:

- A row is at least 64 px high and has two columns.

| Column | Line 1 | Line 2 |
| --- | --- | --- |
| Left, 736 px | Session name at 24 px, wraps, shown whole | "Host: name · 192.168.1.20" at 16 px |
| Right, 320 px, right-aligned | "1/4 players · In progress" at 16 px | "Can join", "Full" or the reason at 16 px |

- A row that cannot be joined has its state in the error colour. It can be selected, so its reason can be read. **Join session** is then disabled and the feedback line repeats the reason.
- Two sessions with the same name are told apart by the host address (E-28). The order is session name, then ID, as today (E-31).
- A session appears only after Start, so every row is in progress. The words are still shown, because section 13.1 asks for the fact.
- The list has the focus when the screen opens, or the address field when the list is empty. Back returns to the main menu with the focus on Join LAN.
- An empty list keeps its delivered text. The manual address works then too.
- Join address with an empty field shows `lan.address.empty`, with a wrong one `lan.address.invalid`. The focus goes to the field.
- A manual address gives the same refusals as the list, in the feedback line.
- **Incompatible (U-11, E-39).** The first part that differs is named, in this order: network version, game release, game content. The row shows the value of the host. The feedback line shows both values for network version and release. Content has no value, because its mark would tell a player nothing. Different rule files are no reason to refuse, because the host sends its rules.
- **Still connected (U-12).** A player who comes back while the old connection has been silent for less than 2 s reads `join.refused.connected`. The session or the address stays, and the button that was used (**Join session** or **Join address**) has the focus, so one press tries again. After 2 s the new connection replaces the old one. The game does not try again by itself. The same text shows when the profile really plays on another computer, which is why it names the other profile.

**Join loading screen (D-13).** It covers the whole view in `#18252B`.

| Element | x, y, width, height |
| --- | --- |
| "Joining", 32 px, centred | 320, 208, 640, 48 |
| Session name, 24 px, centred, wraps. The address stands here until the name is known | 320, 272, 640, 32 or more |
| Status line, 20 px, centred | 320, 344, 640, 32 |
| `join.wait`, 16 px, quiet | 320, 384, 640, 24 |
| **Cancel** | 520, 440, 240, 48 |

- The status goes from "Connecting" to "Receiving the world" to "Ready". It never goes back. No time is added to show a step.
- The screen closes when control or the spectator view is granted. The world is not visible before that.
- Cancel has the focus. Escape and Enter use it. It returns to the LAN sessions screen with "Join cancelled…", as today.
- A refusal, a timeout or an invalid state returns to the LAN sessions screen with the reason in the feedback line. The focus is on the list, or on the address field when an address was used, except for the "still connected" answer.
- A lost or ended host during the join shows the host-loss text in the main menu, once (E-37, E-38).

**Entry notice (D-14).** It uses the delivered place of "Control transferred" at (424, 141, 432, 42), for 4 s, and grows down.

| Case | Text |
| --- | --- |
| Same survivor again | `entry.back` |
| First time in this run | `entry.control` |
| Old survivor dead | `entry.control-dead` |
| Old survivor used by another player | `entry.control-taken` |
| Nobody free | `entry.spectate`, together with the spectator card in its waiting state |

A host gets the same notice after loading a save: `entry.back` for the survivor of the loading profile, `entry.control` for another one (U-13).

**With a page open (U-194).** Over the inventory and the camp window the notice stands in the lower band, see "Bands". While an exit save runs, and on the page of a failed exit, it does not show. A text that stood there is gone. A text that comes meanwhile waits for the play. In the other pages of the in-run menu it stays behind the card, as before.

A change of the survivor during play uses `entry.control` too. It replaces "Control transferred · survivor-07", which shows an internal ID.

**Name label in the world (D-15, UA-23).** The name label of D-15 is the small label above the figure of a player, the `Marker` that `FoundationView.ProjectRoster` draws. Today it shows only "P2". It follows the player, not the survivor.

| Event | Label |
| --- | --- |
| Own survivor | "P1 · You" in the accent colour of today, as delivered |
| Another player takes control, at a join or later | "P2 · Name" above that survivor, from the first state in which the player has control. While the player is still loading there is none |
| The player leaves | It disappears with the same state that gives "… left". The survivor stays and has no label, like every survivor without a player |
| The connection is lost | It stays while the host still waits for the player, up to the limit of the session file. Then it disappears together with "… lost connection" |
| The player returns | It appears above the survivor the player gets, the same one or another. The number is the slot the player has now, so it can differ from before |
| Another player takes over this survivor | The label shows the number and name of the new player. The old text never stays |
| The survivor of the player dies | It disappears. No label stands above a corpse. After Respawn it appears above the new survivor. Today only the own figure is hidden after a death, so this needs a rule for the other players |
| Spectator, or waiting for a survivor | None |
| After loading a save | Only players who are in the session have one |

- Survivors without a player get no label from this phase. Their names stay where they are shown today.
- The text is 16 px, on the delivered dark box, which grows with the text from 96 px to at most 240 px. A longer name ends with an ellipsis. "P2 · " always stays. A name of 40 Chinese characters is 640 px wide, so about a third of it shows. The whole name is in the notice "… joined".
- The delivered rule lifts a label by 28 px when two players are closer than 240 px. With at most 240 px in width two labels side by side do not overlap. At the edge of the screen a label is pushed inward, so there the rule must compare the drawn places.
- With longer words from the expanded catalog the label takes more lines and grows up.

**Joined without a free survivor (U-10).** This player is in the waiting queue at once and gets the next free survivor by the rule of a death. Nothing has to be pressed.

| Part of the spectator card | For this player |
| --- | --- |
| Heading | "Spectating", as delivered |
| Respawn button | Not there. It is not shown as disabled either |
| Its place, x 14, y 54, up to the right padding, 46 px high | "Waiting for a survivor" and below it "You get the next free survivor.", 16 px each. Longer text wraps and pushes the rest down |
| Previous teammate, Next teammate, list of teammates | As delivered. The first of them that can be used gets the focus |
| Camera | Starts at the main building until a teammate is followed |

- When a survivor becomes free, the card closes and `entry.control` shows.
- The state is the same for a returning player whose old survivor is dead or taken when nobody else is free.
- After a later death this player has the normal card with Respawn.

**Host loss for guests (R16).** While the host is silent, panels close as today and the silent-host notice shows. After the limit of the session file the main menu opens with `join.host-lost`. After a normal end it opens with `join.host-ended`, after a defeat with the delivered `campaign.defeat.host-left`. The message shows once.

### Defeat screen (UA-19)

The screen, its cover, its 500 ms guard and its focus rules stay. Only the buttons and two texts change.

| Role | Buttons |
| --- | --- |
| Solo, Host | **New run**, Load save, Main menu |
| Guest | Main menu |

- Three buttons of 168×48 with two gaps of 16 px take 536 of the 544 px and stand in the middle. The text is 20 px. If one text does not fit, all three stack and each is 544 px wide.
- New run opens the run settings screen in the same mode. Load save opens the Load screen. Main menu opens the main menu. None of them saves (D-08).
- Each choice ends the finished run at once, also for the guests. Back on the next screen therefore goes to the main menu.
- The three buttons go through `OutcomeLayout`, which places only two today.

### Critical warnings (R25, UA-20)

Three warnings are announced. All are pictures or text, so the volume does not matter.

| Warning | In play | Inventory, camp window | Map, site panel | In-run menu |
| --- | --- | --- | --- | --- |
| Damage | Red screen edge for 250 ms, health bar pulse | Same edge, health meter in the top row | Same edge, vitals visible | Same edge |
| Approaching night, last 30 s of the day | Clock plate with "!" and "Night is close" | Clock in the bottom row, same text | Clock plate at y 8 | Clock plate above the dark cover |
| Disconnection of a player | "… lost connection" in the stack | Same text in the lower band | Same text | Same text, above the menu |
| Disconnection from the host | Silent-host notice, then the message in the main menu | Panels close, then as in play | Same | The menu stays, the notice is above it |

No other notice can hide or shorten "… lost connection". See [Notice stack](#notice-stack-ua-16-ua-17-ua-24).

**Retaliation is not announced (U-03).** Section 17.7 of the game specification, a decision of the creator from 2026-12-22, says that destroying a portal starts retaliation without a warning, a sound or a delay. Scenario A-46 says the same about critical warnings. R25, its acceptance line, E-53 and the old sentence of section 13.1 still name four warnings. They are corrected with the document work of R27.

Retaliation has no sound, so a muted player misses nothing. Its zombies are visible in the world, and their hits give the damage warning. The check of E-53 is: three warnings show at volume 0 with the inventory open, and a destroyed portal shows no message. The creator reviews this at the end of the phase.

### Order of panels and Escape

The highest open surface in this list gets the input. Escape does one step.

| Order | Surface | Escape | Exists |
| --- | --- | --- | --- |
| 1 | Defeat screen | Nothing | Yes |
| 2 | Saving step of the exit save | Nothing | New |
| 3 | Failed exit save | Return to play | New |
| 4 | In-run menu | Back one page, then close | Yes |
| 5 | Target selector | Closes it | New |
| 6 | Expanded map | Closes it | Yes |
| 7 | Inventory, camp window or site panel | Its own steps: drag, menu, list, bag, field, then close | Yes |
| 8 | Victory card | Goes on to 9 | Yes |
| 9 | Nothing open | Opens the in-run menu | Yes |

Start screens: question of the Load screen, then the join loading screen, then the settings card, then the screen itself. Escape goes back one step and never quits the game.

- Only one surface of rows 5, 6 and 7 is open at a time.
- A click on a surface never reaches the world. Notices are the exception: they are not panels and let clicks through, except on Dismiss.
- Closing a panel never drops a dragged item. It returns to its place.
- A panel closes when its target is out of reach or gone. It shows the delivered text for lost access.
- Death, a new survivor, a silent host and a defeat close rows 5, 6 and 7.
- Held keys are cleared when a surface opens and when it closes.

### Target selector (R21, UA-21, UA-22)

**What exists.** E takes the main building first, then the nearest of rally and building site, then the one nearby inventory. The site panel has its own list of sites. The inventory has the list "Choose a nearby inventory". **What is missing:** a choice between targets of different kinds, and between two equally near ones. Today the game picks one silently.

**Rule.** E with one target in reach works as today. E with two or more opens the selector and does nothing else.

| Row | Counts as |
| --- | --- |
| Main building | One target. Its stash belongs to it |
| Rally | One row with its current offer, for example "Send squad · 25 money" |
| Each building site | One row with its name |
| People and items nearby | One row for all survivors that no player controls, corpses and loot piles, the same ones as in the delivered list. The number counts all of them. It opens the delivered list, or the inventory when there is only one |

If there are only targets of this last row, the delivered list opens at once.

**Order.** Main building, rally, sites from left to right and then by ID, people and items nearby. Distance has no part in it. So two targets at the same distance have a fixed order (E-46), and the order stays while the targets stay (E-48).

**Layout.** A `Surface`, 320 px wide, bottom edge at y 596 (U-38), 16 px padding. Title 20 px, then rows of 44 px with 16 px text that wraps. At most five rows, then it scrolls. With five rows it is about 288 px high and starts at about y 308, below the entry notice and the rally prompt (y 140 to 260). It is drawn above the victory card.

**The own survivor stays visible.** The camera keeps the survivor near x 640. Figure and label take up to 48 px on each side.

| Survivor on the screen | Selector |
| --- | --- |
| x 568 or more | Left of it, x 200 to 520 |
| Less than x 568, for example at the left end of the world | Right of it, x 656 to 976. The notice stack begins at x 984 |

It moves back to the left only when the survivor is at x 608 or more, so it does not jump while the camera follows.

**Keys.** The first row has the focus. Up and Down move and wrap. The key bound to Interact, Enter and Space choose. Escape closes. Movement left and right goes on, and the world too. All other game keys do nothing while it is open. When the focused target goes, the focus passes to another row by itself. When the focus moves within 500 ms after a target came, went or changed its place in the order, by itself or with an arrow, no key chooses until these 500 ms are over (U-186). The arrows still move the focus, and Escape always closes. Later changes do not make the wait longer while the focus stands. A new selector, a focus that stands on its target and an arrow in a selector that did not change answer at once.

**Mouse.** A click on a row chooses it. A click outside closes the selector and does not attack. The lower edge stays, so a row that comes or goes moves the rows above it. So a click counts only when the same target stood under it for 500 ms, or since the selector opened (U-184). Until then it does nothing: it chooses nothing, moves no focus and closes nothing. A place where nothing moved answers at once. One notch of the wheel scrolls one row and moves no focus (U-187).

- When a target goes out of reach, its row goes. When the focused row goes, the row in its place gets the focus, and the keys wait as above. A new target adds its row in its place. With no row left the selector closes silently. With one row left it stays, and nothing is chosen by itself.
- The rally row sends exactly the offer it shows. After a changed offer the row is disabled for 1 s, as in Phase 8. A blocked offer shows its reason and the row is disabled.
- The world hint reads `target.hint` with the bound key while two or more targets are in reach. The rally prompt then shows its offer without "E:", so it never promises what E does not do.
- A choice whose target has just gone shows the delivered text for lost access in the notice slot of the HUD.
- A spectator has no selector.

### Surfaces of section 13.1

| Surface | State | Notes |
| --- | --- | --- |
| Main menu | Changed here | New run solo and hosted, LAN list and manual join through Join LAN, Load, Settings, Quit |
| Host / lobby | Changed here | There is no waiting room. The session name is on the run settings screen and in the in-run menu. The address is in the in-run menu. Participants and capacity are in the delivered roster. Start and resume are Start on the run settings screen. Join and compatibility states are in the LAN list |
| HUD | Changed here | Notices and the player names above the figures added. Texts move into the catalog |
| People menu of the main building | Delivered | No change |
| Food sale | Delivered | No change |
| Inventory | Delivered | Texts move into the catalog. Filters are Phase 12 |
| Shared stash | Delivered | Same |
| Nearby NPC, corpse, loot pile | Delivered | Reached through the target selector when other targets are near |
| Construction site and structure | Delivered | Same |
| Rally point | Delivered | Prompt without "E:" when several targets are in reach |
| Minimap and expanded map | Delivered | Must show the same explored ground after load and late join |
| Spectator | Changed here | Entry notice and waiting state without Respawn added |
| Save / load | New here | Load screen, Save game, exit save, notices |
| Victory | Delivered | Its Main menu button opens the leave question, which now saves first |
| Defeat | Changed here | Load save added |

No other surface of the table is missing.

### Values the screens need

| Value | From | Used by |
| --- | --- | --- |
| Per save: run ID, run name, kind, sequence, day, night or day, outcome, save time, release, compatibility and reason | Header of the save file, readable without the whole save | Load screen, recovery line |
| Open-run record: run ID, mode, closed normally or not | Local file of the profile | Recovery line |
| State of the save: running, done, failed with a reason | Host, local only | Notices, in-run menu, exit pages |
| Session row: name, host, address, players, limit, protocol, release, content | LAN discovery | LAN sessions screen |
| Refusal: the part that differs, with the network version and release of the host, or "still connected" | Greeting with a fixed first part, before any control | Feedback line |
| Smallest value, largest value and step of the six rows | `session-save.json`, section `hostSettings` | Run settings screen |
| Name of the active profile | Local profile | Settings and Sound page |
| Session events with a sequence: joined, left, lost, with the name | Host to all | Notice stack |
| Slot, name and controlled living survivor of each player | Host to all, in the roster of today | Name label |
| Entry result: same, new, old one dead, old one taken, waiting in the queue, and the name | Host to the joiner | Entry notice, spectator card |
| Configuration error: file, field, value, reason key with numbers | Validators | Run settings screen |

A late joiner does not get old session events.

## UI Considerations

Applicable state considerations resolved: 40 covered, 4 backstop, 0 unresolved. The copy for each state is in the Copywriting Contract.

| Category | Element(s) | Status | Resolution / Reason |
| --- | --- | --- | --- |
| empty | Load screen without saves | ✅ covered | "No saved runs" with a note, Load and Delete disabled, focus on Back |
| empty | LAN list without sessions | ✅ covered | The delivered text shows and the manual address works |
| empty | Address field | ✅ covered | "Enter a host address first." and the focus goes to the field |
| empty | Run name or number field | ✅ covered | Error border, reason in the side panel, Start disabled |
| empty | Run without a save after an abnormal end | ✅ covered | No recovery line and no error |
| empty | Target selector whose last row goes away | ✅ covered | It closes silently |
| loading | Load screen while reading | ✅ covered | "Reading saves…" after 200 ms, Back works |
| loading | Start pressed | ✅ covered | "Starting…" and the screen is disabled until the run opens or an error shows |
| loading | Joining | ✅ covered | Full screen with name, status and Cancel. No world before control or the spectator view |
| loading | Save running | ✅ covered | "Saving…" for the host and the world goes on |
| loading | Exit save running | ✅ covered | Own page without buttons, guests stay connected |
| error | Broken configuration file | ✅ covered | File, field, value and reason in the side panel, and the run stays on the screen |
| error | Wrong value on the screen | ✅ covered | The same four parts, Start disabled, the typed text stays |
| error | Damaged or incompatible save | ✅ covered | Listed with its reason, cannot be loaded, can be deleted |
| error | Hosted start fails on the network | ✅ covered | One sentence in the side panel, the values stay and Start can be used again |
| error | Load fails after Start | ✅ covered | Back to the Load screen with the save and the reason, files unchanged |
| error | Manual or dawn save fails | ✅ covered | The notice stays until dismissed and names the reason |
| error | Exit save fails | ✅ covered | Retry save, Return to play, Leave without saving |
| error | Delete fails or the file is gone | ✅ covered | A failure keeps the row with a reason. A missing file removes the row silently |
| error | Join refused, timed out or host lost | ✅ covered | The reason names the part that differs. A lost host leads to the main menu once |
| error | Return while the old connection still counts | ✅ covered | A clear text asks to try again in a few seconds, and the join button keeps the focus |
| error | LAN row that cannot be joined | ✅ covered | The row names the reason: full, ended, network version, release or content |
| error | Chosen target just went away | ✅ covered | The delivered text for lost access shows and nothing is done |
| error | Camp falls during the exit save | ✅ covered | The save finishes as a normal exit save and the defeat screen shows |
| populated | Notice stack in play and over each panel | 🧪 backstop | Rendered run: no notice covers a HUD part, a tab, a Close button, the drop field or the action row |
| populated | Run settings and Load at both window sizes | 🧪 backstop | Rendered run: every control is inside the window and can be reached with keyboard and mouse |
| partial | Joined with no free survivor | ✅ covered | The spectator card shows the waiting state without Respawn, and the next free survivor is given |
| partial | Damaged save with some readable facts | ✅ covered | Readable facts are shown, the rest uses the "unknown" texts |
| partial | One row of the configuration cannot be read | ✅ covered | That row is empty and disabled, the others show their values |
| partial | Rally offer that cannot be used now | ✅ covered | The row is disabled and shows its reason, the other rows work |
| partial | Run deleted only in part | ✅ covered | The rows that are left stay and the reason shows |
| overflow | More runs or saves than fit | ✅ covered | Each pane scrolls on its own, title and footer stay |
| overflow | More notices than fit | ✅ covered | The order of importance decides. A failed save waits and comes back |
| overflow | A lost connection while a failed save is open over a full screen | ✅ covered | Both show side by side. The lost connection always gets its place and its full 6 s |
| overflow | In-run menu higher than 640 px | ✅ covered | Buttons and state line scroll, the clock plate stays free |
| overflow | More than five targets in reach | ✅ covered | The selector scrolls. People, corpses and loot share one row |
| zero-one-many | Saves in a run, targets, seconds | ✅ covered | Texts have a form for one |
| zero-one-many | Players 1, 3 and 4 of 4 | ✅ covered | 3 of 4 can join, 4 of 4 shows "Full" |
| long-text | Run and session names of 40 Chinese characters | ✅ covered | Shown whole, wrapped, the row grows |
| long-text | Player name in the world label | ✅ covered | At most 240 px, then an ellipsis. The number of the player always stays |
| long-text | Long reasons and field paths | ✅ covered | They wrap in the side panel, which scrolls |
| long-text | The complete expanded catalog | 🧪 backstop | Rendered run with the expanded catalog: nothing is cut and every action can be reached |
| long-text | Names with letters outside Latin | ✅ covered | They are readable in every list, notice and label (U-08) and are equal after a load |
| populated | Three warnings at volume 0 with the inventory open | 🧪 backstop | Rendered run: damage, approaching night and disconnection show, and a destroyed portal shows no message |

## Verification handoff

Pure tests can prove:

- ranges, steps, rounding, untouched file values and the fields each row writes;
- the state of Start for every wrong or empty input, and the four parts of each error;
- order, labels and facts of the Load screen, selection after a delete, and the states of a row;
- the notice stack: place by open panel, order, times, replacement and the rule for guests;
- a lost connection while a failed save is open: over every panel it shows for its full 6 s, also with three at once and with long text;
- that no notice and no Dismiss button meets the drop field, the key hints, the clock or the alarm sign, for each window size that `InventoryScreenFrames` places;
- the name label for each event of its table, and its width and height with near players and long names;
- the side of the target selector for each place of the survivor;
- the height of the in-run menu for solo and host;
- the steps of the exit save for Leave, Quit and closing the window, with a second close request and a defeat in each step;
- that the ranges on the screen follow `hostSettings`;
- the state of the spectator card for a player who never had a survivor;
- the choice and order of the target selector, also with equal distances;
- the panel order and the Escape steps;
- the text of each entry result and refusal;
- that every key exists in both catalogs and no player text stands in code.

Existing tests that pin a changed text or button change in the same plan, to equally exact checks. This concerns the marker text of other players, the main menu buttons, the leave texts of the in-run menu, the defeat buttons and the LAN rows.

The rendered asset cases that [04-HANDOFF.md](../04-asset-production/04-HANDOFF.md) gives to Phase 9 stay as they are (R26). This contract adds none.

### Rendered checks

Nothing below was seen for this contract. Check at 1280×720 and 1920×1080:

1. Main menu with and without the recovery line, with a name of 40 Chinese characters.
2. Run settings: new solo, new hosted, changed rows, 29.5 and 30 minutes, each kind of error, locked form.
3. Buttons of 176 px on the Load screen with the font of the start menu.
4. Load screen: a run name of 40 Chinese characters, empty, one run, many runs, damaged and incompatible rows, both questions.
5. In-run menu with six entries, the save line with a failure, name and address of the host, the Controls page, and the clock above the cover.
6. All pages of the exit save.
7. Notices in solo play, with four players, over the inventory, the camp window, the site panel, the map and the in-run menu. In the inventory also during a drag to "Drop on the ground", with a failed save, a lost connection and the alarm sign at once.
8. LAN row and join loading screen with a session name of 40 Chinese characters, each refusal, each entry notice, the spectator card in its waiting state.
9. Target selector with two and with seven rows, beside the rally prompt, over the victory card, and at both ends of the world. The own survivor is visible each time.
10. Defeat screen with three buttons.
11. Focus ring, main button and selected row side by side on each start screen.
12. Name labels of four players close together, with a name of 40 Chinese characters.
13. Every screen with the expanded catalog.

## Conflicts and how they are resolved

| Conflict | Resolution |
| --- | --- |
| R25 and E-53 name four warnings. Section 17.7 and A-46 exclude retaliation | Settled by U-03: three warnings. See [Critical warnings](#critical-warnings-r25-ua-20). The words in R25, E-53 and section 13.1 are corrected with the document work of R27 |
| D-08 says that a defeat writes no save. An exit save can be under way when the camp falls | Settled by U-15: that save started before the defeat and finishes. The defeat itself starts none |
| R23 says that sound and keys are already stored per profile. The code stores them per computer | Settled by U-14: they move to the profile, and the texts that say "on this computer" change |
| D-14 writes "No free survivor" with a dash | Two short sentences with the same words |
| R22 lists the LAN list and manual join as menu entries. Today one button opens both | One entry, Join LAN. Both are on its screen |
| Section 13.1 lists a lobby. The creator chose no waiting room | Its facts are spread over existing surfaces, as the table shows |
| Phase 8: the rally prompt says "E: Send squad" and E sends at once. R21 asks for a selector | With several targets the prompt drops "E:" and the selector sends the same offer. With one target nothing changes |
| Phase 8: the defeat screen says "Both choices" | The text changes to "Each choice" |
| The texts of the leave question say that progress is lost | New texts, because the exit is saved |
| Catalog rows `save.end-unsaved`, `save.confirm-unsaved`, `save.failure` and `session.save-end` were made for the asset fixture and use other words | They stay for the fixture. The game uses the keys of this contract |

## Registry Safety

| Registry | Blocks Used | Safety Gate |
| --- | --- | --- |
| none | none | not applicable |

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS (not applicable, Tool none)

**Approval:** approved 2026-12-29 by the UI checker in its second round. Its six remaining recommendations are worked in. Nothing was rendered, so the rendered checks above stay open until the screens exist.

## Assumptions

Made in an unattended run. Each one can be changed without touching a save format. UA-2 to UA-7 and UA-20 are settled by U-03, U-04 and U-05 in [09-DECISIONS.md](09-DECISIONS.md).

| ID | Assumption | Reason |
| --- | --- | --- |
| UA-1 | The main menu has six buttons in two columns: New solo run, New hosted run, Load game, Join LAN, Settings, Quit. Sound and Controls move behind Settings | R22 names these entries. Two columns leave room for the recovery line |
| UA-2 | The recovery line goes away after its run is started, after Dismiss, or after another run is started. It loads in the mode the run had | D-16 leaves this open. One record is enough for this rule |
| UA-3 | Both wave percentages go from 10 to 200 % in steps of 10. Typing accepts every whole percent | The highest shipped wave stays near the stress target of 300 zombies. Every count stays far below the limit of 1000 |
| UA-4 | Scaled counts round to the nearest whole number, a half up, never below 1 | D-01 asks for at least 1. Whole numbers give the same result on every computer |
| UA-5 | Start night and days between stages go from 1 to 30 on the screen | The files allow far more, but a stepper needs a range a player can use |
| UA-6 | Day length is 1 to 30 min and night length 2 to 30 min | The host can make both shorter and longer. 2 min lets a night release its whole wave, which takes 90 s |
| UA-7 | A file value outside the screen range or off its step is accepted unchanged | The file is valid. The screen must not change what the host did not touch |
| UA-8 | Start stays enabled for a file error and reads the files again | R10 says that Start shows the error. The host can correct the file and go on |
| UA-9 | The locked form shows no range, no default and no change mark | The current files do not matter for a saved run (R7) |
| UA-10 | Dates are local time as year-month-day and 24 hours | Clear in every country, and it needs no locale |
| UA-11 | A double click on a save does not load it | Load has two modes, so a double click would have to guess one |
| UA-12 | The question before a delete has Keep in focus. There is no undo | Deleting is the only action here that cannot be taken back |
| UA-13 | Back on the Load screen always goes to the main menu, also after a defeat | The finished run has ended by then, so there is no screen to return to |
| UA-14 | The leave question stays, although leaving now saves | A wrong press would still end the session for every player |
| UA-15 | The host's address for manual join stands in the in-run menu | Section 13.1 asks for it, and the port is open only after Start |
| UA-16 | Save and session notices share one stack at the top right. Over full screens they use a free band below the drop field | The only corner without a HUD part. The band covers no control and no text |
| UA-17 | A failed save is dismissed by its button, or by closing the in-run menu that showed it | A notice in play has no keyboard focus |
| UA-18 | A refused or timed out join returns to the LAN sessions screen. A lost host returns to the main menu | The player wants to pick another session after a refusal. E-38 asks for the menu after a lost host |
| UA-19 | Each button of the defeat screen ends the finished run at once | Same rule as today for New run and Main menu |
| UA-20 | Retaliation gets no warning | The creator's decision in section 17.7 is explicit, and R25 repeats a sentence that it had replaced |
| UA-21 | Corpses, loot piles and people share one selector row | After a fight there can be many. The delivered list shows them one by one |
| UA-22 | The selector order is by kind and place, not by distance | Distance changes with every step, and then rows would jump |
| UA-23 | The name label of D-15 is the marker above the figure, with number and name | It is the only label that already follows the player. The large map names players in the same words |
| UA-24 | A lost connection goes before every other notice. A failed save can wait for it | The first is over in 6 s, the second stays until it is dismissed |
