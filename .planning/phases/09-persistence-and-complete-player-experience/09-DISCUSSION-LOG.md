# Phase 9: Persistence and complete player experience - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-28
**Phase:** 09-persistence-and-complete-player-experience
**Areas discussed:** Run settings screen, Save rules, Load list and save feedback, Join and reconnect feedback

---

## Run settings screen

### Wave counts

| Option | Description | Selected |
|--------|-------------|----------|
| One strength control (Recommended) | One "Zombie numbers" percentage scales all ten counts | |
| All ten numbers | A table with one row per stage, regular and retaliation count editable | |
| Two controls | One percentage for regular night waves and one for retaliation waves | ✓ |

**User's choice:** Two controls

### Input style

| Option | Description | Selected |
|--------|-------------|----------|
| Stepper with typing (Recommended) | Minus and plus buttons and a number field that accepts typing; range shown | ✓ |
| Sliders | A slider per row with the value beside it | |
| Typed number fields only | Plain number fields | |

**User's choice:** Stepper with typing

### Time units

| Option | Description | Selected |
|--------|-------------|----------|
| Minutes (Recommended) | 10 min and 5 min, half-minute steps; the run stores seconds | ✓ |
| Seconds | 600 s and 300 s, as in time.json | |
| You decide | Left to planning | |

**User's choice:** Minutes

### Reset

| Option | Description | Selected |
|--------|-------------|----------|
| Mark and reset all (Recommended) | A changed row shows its file value; one Reset to defaults button | ✓ |
| Reset per row | As above, plus a reset button on each changed row | |
| No reset | Values are simply edited | |

**User's choice:** Mark and reset all

---

## Save rules

### Exit save

| Option | Description | Selected |
|--------|-------------|----------|
| One exit save, kept apart (Recommended) | One exit save slot per run, replaced by the next exit; dawn autosaves untouched | ✓ |
| Counts as an autosave | One of the three newest autosaves, as session-save.json lists it | |
| Kept like a manual save | Every exit save stays until deleted | |

**User's choice:** One exit save, kept apart

### Major release

| Option | Description | Selected |
|--------|-------------|----------|
| Within 0.1.x (Recommended) | Below 1.0 the second number is the major release | |
| All of 0.x | Every build below 1.0 loads every earlier 0.x save | |
| A separate save generation number | Raised only when a break is chosen on purpose | |

**User's choice:** Free text: "currently should support old saves. So add new parameters to saves. If something breaking will be planned - you will notify me. Now no plans for breaking changes"
**Notes:** Recorded as: every older save stays loadable, new formats only add parameters, and a breaking change needs the creator's approval before it is planned.

### Older save

| Option | Description | Selected |
|--------|-------------|----------|
| Keep them, same run (Recommended) | Nothing removed; numbering continues after the highest save | ✓ |
| Continue as a new run | Playing on from an older save starts a separate run entry | |
| Ask the host | The host chooses on loading an older save | |

**User's choice:** Keep them, same run

### Defeat

| Option | Description | Selected |
|--------|-------------|----------|
| Nothing new (Recommended) | No save at defeat and no exit save from the defeat screen | ✓ |
| One final defeat save | A save marked "Defeat" is written once | |
| You decide | Left to planning | |

**User's choice:** Nothing new

---

## Load list and save feedback

### List layout

| Option | Description | Selected |
|--------|-------------|----------|
| Runs folded, newest open (Recommended) | One header row per run, newest open, Continue on the header | |
| Two panes | Runs on the left, the saves of the selected run on the right | ✓ |
| All rows open | Every save of every run in one scrolling list | |

**User's choice:** Two panes

### Load step

| Option | Description | Selected |
|--------|-------------|----------|
| Through the settings screen (Recommended) | Load solo and Load hosted open the locked run settings screen with Start | ✓ |
| Load at once | The run starts immediately; stored values shown in the save pane | |
| You decide | Left to planning | |

**User's choice:** Through the settings screen

### Feedback

| Option | Description | Selected |
|--------|-------------|----------|
| Short HUD notice (Recommended) | "Saving…", then "Saved" or "Autosaved"; a failure stays with its reason; host only | ✓ |
| Menu line only | Result under the Save button; autosave silent unless it fails | |
| Notice for everyone | Guests also see "Host saved the game" | |

**User's choice:** Short HUD notice

### Names

| Option | Description | Selected |
|--------|-------------|----------|
| Profile name and date (Recommended) | Run "<profile name>'s camp"; save label by kind and day with date and time | ✓ |
| Numbered runs | "Run 1", "Run 2"; same save labels | |
| You decide | Left to planning | |

**User's choice:** Profile name and date

---

## Join and reconnect feedback

### Catch-up

| Option | Description | Selected |
|--------|-------------|----------|
| Loading screen with steps (Recommended) | Session name, status line and Cancel; the world appears with control | ✓ |
| Watch the camp | Live camp as spectator with a "Joining…" banner | |
| You decide | Left to planning | |

**User's choice:** Loading screen with steps

### Assignment

| Option | Description | Selected |
|--------|-------------|----------|
| Short notice on entry (Recommended) | "You are back as <name>", "You now control <name>", or the spectating notice | ✓ |
| Confirm before entering | A card on the loading screen waits for Enter | |
| No message | The player simply appears | |

**User's choice:** Short notice on entry

### Notices

| Option | Description | Selected |
|--------|-------------|----------|
| Short notices (Recommended) | Joined, left and lost connection on every screen | ✓ |
| Only departures | Leaving and lost connection only | |
| None | No notices | |

**User's choice:** Short notices

### Recovery

| Option | Description | Selected |
|--------|-------------|----------|
| Hint on the main menu (Recommended) | One line with a button that loads the last successful save | ✓ |
| Load list only | No hint | |
| You decide | Left to planning | |

**User's choice:** Hint on the main menu

---

## Claude's Discretion

- Range, step and rounding of the two wave percentages.
- Wording and duration of notices, labels and the recovery line.
- Placement and visual treatment of the new screens and notices.
- Main menu order, configuration error layout, damaged save rows, delete confirmation.
- When the recovery line disappears.

## Deferred Ideas

None.
