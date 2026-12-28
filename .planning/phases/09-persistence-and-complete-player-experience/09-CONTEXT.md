# Phase 9: Persistence and complete player experience - Context

**Gathered:** 2026-12-28 (Europe/Paris)
**Status:** Ready for planning

<domain>
## Phase Boundary

A run is saved on disk and can be resumed solo or on the LAN with the values it started with. The host saves by hand, at each dawn and on exit, and picks runs and saves from a Load list. Late join, reconnect, host loss and join compatibility are complete. Every menu, session rule and map rule of the 0.1 specification is present and usable, with all player-facing text in the English catalog.

</domain>

<spec_lock>
## Requirements (locked via SPEC.md)

**27 requirements are locked.** See `09-SPEC.md` for full requirements, boundaries, and acceptance criteria (37 criteria, 53 edge criteria, 2 negative criteria).

Downstream agents MUST read `09-SPEC.md` before planning or implementing. Requirements are not duplicated here.

**In scope (from SPEC.md):**

- Save files on disk: manual, dawn and exit saves, three kept autosaves per run, named runs, Load list with delete
- The full gameplay configuration stored in each run and save
- Save format version, conversion of older formats inside one major release, refusal across major releases
- Run settings screen before a new run (solo and hosted), read-only on load
- On-screen configuration errors; every shipped configuration file read and documented
- LAN list facts, late join as spectator or random survivor, reconnect to the same survivor, host loss recovery, join compatibility
- Dawn events once and shared map knowledge through save, load and late join
- Load, Save and Settings entries in the menus; every text in the English catalog
- Warnings visible with muted sound; the Phase 9 rendered asset cases
- Amendments of the 0.1 specification, REQUIREMENTS.md and ROADMAP.md

**Out of scope (from SPEC.md):**

- Listening verdicts for the 95 sounds, and any listening list or page — moved to Phase 10 by the creator (2026-12-28)
- Interface scale setting and the 150% inventory fit — the creator keeps the present stretching (2026-12-28)
- Window mode and resolution settings — the creator chose none
- Applying edited configuration files to saved runs, and the 11.2 recalculation rules — replaced by the frozen configuration
- A waiting lobby where guests gather before Start — the creator chose settings, then start
- Remembering changed run values as the host's defaults for the next run — values live in the run only
- Editing values on the screen beyond the three groups — all other values stay file-only
- Load from the in-run menu — Load is on the main menu and the defeat screen
- A time limit for the pause caused by a save — performance belongs to Phase 10
- Loading saves across major releases — breaking changes are allowed there
- Real Windows–Linux LAN on separate computers — Phase 10 release evidence
- Four-player game-window tests — Phase 11
- Host migration, internet play, accounts, a locale switch — excluded by the 0.1 specification
- Inventory filtering — Phase 12

</spec_lock>

<decisions>
## Implementation Decisions

These decisions settle the three assumptions that `09-SPEC.md` left open and add the presentation choices of the discussion. Where a decision narrows a SPEC sentence, the decision is the creator's later word and the SPEC text is updated with it (see D-01 and D-05).

### Run settings screen

- **D-01:** Show the zombie wave counts as two controls: one percentage for the regular night waves and one for the retaliation waves. Each percentage scales that count in every stage of `zombie-progression.json`. The per-stage numbers stay file-only. This replaces "regular and retaliation wave counts" as separate numbers in SPEC requirement 9; amend that sentence with the other document edits of requirement 27. The scaled counts must pass the same checks as the file fields (requirement 10), and an error names the screen control with its value and reason.
- **D-02:** Each value row is a stepper: minus and plus buttons and a number field that also accepts typing. Show the allowed range beside the value.
- **D-03:** Show the day length and night length in minutes, changed in half-minute steps. The run stores seconds, as `time.json` does.
- **D-04:** Mark a changed row and show its file value beside it (for example "default 2"). One "Reset to defaults" button restores every row to the file values.

### Save rules

- **D-05:** The exit save is kept apart from the autosaves. Each run has one exit save slot, and the next exit of that run replaces it. The keep-three rule counts dawn autosaves only. `session-save.json` lists "normal-host-exit" under the autosave triggers today; change the file and its field documentation to this rule. Replace the old exit save only after the new one is fully written, as edge criterion E-04 demands for autosaves.
- **D-06:** Every older save stays loadable. A new save format adds parameters to the old one and the loader fills them when it converts an older save. No breaking change is planned. A change that would stop older saves from loading needs the creator's approval before it is planned; ask first. The save carries the compatibility mark that requirement 8 needs, and it keeps one value until the creator approves a break. The refusal path for another major release is built and tested with a made-up test save only. — **Reversibility:** one-way — every save written by a released build must keep loading; undoing this needs a creator-approved break and leaves players' saves unusable.
- **D-07:** Loading an older save of a run and playing on keeps the newer saves of that run. The run stays one entry in the list. New saves continue the run's numbering after the highest existing save, and the keep-three rule goes on by that numbering (edge criterion E-06).
- **D-08:** A defeat writes no save, and leaving the defeat screen writes no exit save. The Load list keeps the run's earlier saves, so the host can return to a point before the defeat. The result shown for a save is therefore "in progress" or "victory".

### Load list and save feedback

- **D-09:** The Load screen has two panes: the runs on the left, newest first, and the saves of the selected run on the right, newest first. Each save row shows the six facts of requirement 4.
- **D-10:** The save pane has "Load solo" and "Load hosted". Both open the run settings screen with the stored values locked and one Start button. This is the same path as a new run, and a hosted session becomes visible on the LAN only at Start.
- **D-11:** The host sees a short notice in a HUD corner: "Saving…", then "Saved" or "Autosaved" for a few seconds. A failure notice stays until the host dismisses it and names the reason. Guests see no save notice.
- **D-12:** The default run name is "<profile name>'s camp". A save is labelled by its kind and day, for example "Autosave · Day 4", "Manual save · Day 4 night" and "Exit save · Day 5", with the save date and time beside it.

### Join and reconnect feedback

- **D-13:** Between Join and control, the joiner sees a full loading screen with the session name, a status line ("Connecting", "Receiving the world", "Ready") and Cancel. The world appears only when control or the spectator view is granted.
- **D-14:** On entry the player gets a notice for a few seconds that names the place: "You are back as <name>", "You now control <name>" with the reason when the old survivor is dead or taken, or "No free survivor — you are spectating".
- **D-15:** Every player in the session sees a short notice when someone joins, leaves or loses the connection: "<name> joined", "<name> left", "<name> lost connection". The survivor's name label follows its controller.
- **D-16:** After a run that did not end normally, the main menu shows one line at the next start: the run name, that it did not end normally, and a button that loads its last successful save through the locked settings screen (D-10). The line needs a record that a run was open and was not closed by Leave or Quit. A run with no save shows no line (edge criterion E-36).

### Claude's Discretion

- The allowed range and step of the two wave percentages (D-01), and how a scaled count is rounded. Keep a count of at least one where the file has one.
- The exact wording of all notices, labels and the recovery line, within the catalog rules of requirement 24, and how long a notice stays.
- Placement, sizes and visual treatment of the run settings screen, the two Load panes, the loading screen and the notices, in the style of the existing menus.
- The order of the main menu entries, the layout of a configuration error with its four parts, the look of a damaged or incompatible save row, and the delete confirmation.
- Whether the recovery line (D-16) disappears after the run is loaded once or after the host dismisses it.

</decisions>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Scope and requirements

- `.planning/phases/09-persistence-and-complete-player-experience/09-SPEC.md` — Locked requirements — MUST read before planning. D-01 and D-05 change two of its sentences.
- `.planning/ROADMAP.md` — Phase 9 goal, success criteria and delivery boundary; requirement 27 lists the edits it needs.
- `.planning/REQUIREMENTS.md` — WORLD-04, WORLD-06, WORLD-07, SESSION-01 to SESSION-06, SAVE-01 to SAVE-08, DATA-01 to DATA-04, UX-01 to UX-07.
- `specs/0.1/initial-spec.md` — §3.2 and §12.2 (grace count and first scheduled night), §5.6 (legacy layouts), §10 (sessions), §11.1 and §11.2 (save content and changed settings), §13.1 and §13.2 (screens and preferences), §17 (dated amendments).
- `.planning/phases/04-asset-production/04-HANDOFF.md` — The rendered asset cases assigned to Phase 9.

### Earlier decisions that still hold

- `.planning/phases/08-zombie-campaign-and-outcomes/08-CONTEXT.md` — Map and victory card input rules, host-only Continue, the campaign state handoff.
- `.planning/phases/06-survivors-inventory-and-combat/06-CONTEXT.md` — Panels that do not pause the world, succession and spectating.
- `.planning/phases/07-camp-economy-and-development/07-CONTEXT.md` — Camp roles a departing guest's survivor returns to, and once-only dawn events.

### Configuration and content

- `src/godot-game/game/content/config/session-save.json` — Session limits, timeouts, autosave count and triggers (D-05 changes the triggers).
- `src/godot-game/game/content/config/time.json` — `daylightSeconds`, `nightSeconds`, `firstScheduledNight`, `openingWaveFreeDays`, `escalationIntervalDays`.
- `src/godot-game/game/content/config/zombie-progression.json` — `intervalDays` and the per-stage `regularPerPortal` and `retaliationPerPortal` that D-01 scales.
- `src/godot-game/game/content/ui/session-save-outcomes.json` — Authored fixture of the saves list, join and outcome states.
- `src/godot-game/game/content/text/en.json` — The English catalog all text moves into.
- `docs/content/fields.md` — Field documentation that requirement 11 completes.

### Architecture and workflow

- `docs/architecture/decisions/0003-state-and-engine.md` — Host-owned state and engine views.
- `docs/workflow/ai-collaboration.md` — Phase branch and pull request rules.
- `docs/workflow/local-testing.md` and `docs/workflow/verification.md` — Test selection, the fresh-clone rule and evidence.
- `docs/workflow/engine-defects.md` — Known engine defects and their workarounds.

</canonical_refs>

<code_context>
## Existing Code Insights

Paths are under `src/godot-game/`. The Background section of `09-SPEC.md` has the fuller state.

### Reusable Assets

- `core/session/SessionPersistence.cs` and `core/snapshot/RunSnapshotCodec.cs` (version 2): capture and restore a run in memory with many restore checks. The save file builds on them and adds configuration, run name, save time, release and player-to-survivor links.
- `game/foundation/LocalFile.cs`: atomic file replacement, already used for profiles and settings.
- `game/foundation/menu/`: `FoundationMenu`, `FoundationRunMenu`, `RunMenuModel` and the Sound and Controls panes; `LocalProfileService` supplies the profile name for D-12 and the stable player identity for reconnect.
- `game/foundation/network/DiscoveryCodec.cs` and `EnetConnectionService.cs`: LAN discovery, manual address and the connection the join and compatibility work extends.
- `game/content/ui/session-save-outcomes.json`: authored states for the saves list (empty, list, loading, saved, failed) and for joining.

### Established Patterns

- Host state is separate from engine views; input contexts close held actions when the foreground owner changes. New screens and notices follow this.
- Panels leave the world running and consume their own input. Priced and host-only actions are checked again when the host accepts them.
- Configuration is read and validated at run start; the frozen configuration stores those read values in the run.

### Integration Points

- Start and Host session on the main menu open the run settings screen instead of starting the world at once; the Load panes lead to the same screen (D-10).
- The dawn step, which already lists "autosave" among `dawnEvents` in `time.json`, triggers the autosave and the HUD notice (D-11).
- Leave and Quit in the in-run menu, and closing the window, go through the exit save (D-05), except from the defeat screen (D-08).
- The roster and join path gain the remembered player-to-survivor link, the assignment notice (D-14) and the session notices (D-15).

</code_context>

<specifics>
## Specific Ideas

- The creator's words on save compatibility: "currently should support old saves. So add new parameters to saves. If something breaking will be planned - you will notify me. Now no plans for breaking changes".
- The creator chose two wave percentages over one strength control and over a table of all ten numbers.
- The creator chose the two-pane Load screen over a folded list.

</specifics>

<deferred>
## Deferred Ideas

None — discussion stayed within phase scope.

</deferred>

---

*Phase: 09-persistence-and-complete-player-experience*
*Context gathered: 2026-12-28*
