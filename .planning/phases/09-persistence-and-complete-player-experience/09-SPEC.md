# Phase 9: Persistence and complete player experience — Specification

**Created:** 2026-12-28
**Ambiguity score:** 0.11 (gate: ≤ 0.20)
**Requirements:** 27 locked

## Goal

A run changes from "lost when the game closes" to "saved on disk, resumable solo or on the LAN with the values it started with", and every screen, session rule and map rule of the 0.1 specification is complete and usable.

## Background

The state on `dev` at `1b3b3f0e`, from a read of the code (paths under `src/godot-game/`):

- **No run is written to disk.** `core/session/SessionPersistence.cs` and `core/snapshot/RunSnapshotCodec.cs` (`Version = 2`) capture and restore a run in memory, with many restore checks (`RUN_SNAPSHOT_*`). Only tests call them. The Leave and Quit texts say that progress is lost. `game/foundation/LocalFile.cs` already replaces files atomically for profiles and settings.
- **The snapshot holds no configuration, run name, save time or release.** It holds world, people, inventories (with legacy layouts), combat, loot, succession, camp, campaign and explored ground.
- **Menus.** The main menu has a profile picker, Start, Host session, Join LAN, Sound, Controls and Quit. The in-run menu has Resume, Sound, Controls, Leave and Quit. There is no Load, no Save, no Settings entry and no screen before a run starts: Start and Host begin the world at once.
- **LAN.** Discovery by multicast and a manual address exist. A late join works while the world runs. The list row shows no "in progress" state. A joiner with no free survivor is refused as "Full" instead of spectating, and gets the lowest free survivor, not a random one. A returning player is treated as a new joiner. After host loss guests see a message and return to the menu; the host has nothing to recover.
- **Compatibility** is a protocol number and a fixed content string. The configuration is not part of it.
- **Configuration.** 19 files in `game/content/config/`; 16 are read. `session-save.json`, `presentation.json` and most of `local-preferences.json` are not read. An invalid file shows the player only "Could not start the scene…"; the file and field go to the console. The zombie start night is `time.json` `firstScheduledNight: 2` with `openingWaveFreeDays: 1`.
- **Map.** Shared explored ground, the minimap strip and the expanded map exist, and explored ground is in the snapshot.
- **Text.** Camp and campaign text comes from `game/content/text/en.json`. Main menu, in-run menu and connection messages are English text in code.
- **Player settings.** Sound volumes and key bindings are stored once per computer, not per profile (corrected on 2026-12-29, U-14). There are no display settings; the game opens at 1280x720 and the picture stretches with the window.

Creator decisions of 2026-12-28 change the 0.1 specification for this phase: a run keeps the whole configuration it started with (section 11.2 said the current files apply on load), no display or interface scale settings are added (section 13.2 proposed them), and all listening moves to Phase 10.

## Requirements

Global IDs in brackets name the REQUIREMENTS.md entries each local requirement serves.

1. **Manual save** [SAVE-01, WORLD-07]: The host can write a manual save of the running run to disk from the in-run menu at any time while play continues for every participant.
   - Current: No save action and no save file exist.
   - Target: The in-run menu of the host has Save. It writes one new save of the run; the world does not stop or pause, and the host sees "Saved" or an error.
   - Acceptance: In a run with a fight in progress, Save creates one new loadable save and the game clock advances during and after the save on host and guest.

2. **Dawn autosave and retention** [SAVE-01, SAVE-02]: The game writes one autosave at each dawn and keeps only the latest three autosaves per run; manual saves are never removed by this rule.
   - Current: No autosave exists.
   - Target: Each dawn of a hosted or solo run writes one autosave. After the fourth, the oldest autosave of that run is removed. Manual saves and other runs are untouched.
   - Acceptance: After five dawns with two manual saves, the run has exactly three autosaves (the newest three) and both manual saves.

3. **Exit save** [SAVE-01, SAVE-05]: Leave to main menu and Quit save the run first; when that save fails the host chooses Retry, Return to play, or Leave without saving.
   - Current: Leave and Quit ask for confirmation and lose the run.
   - Target: Both write an exit save and then leave. Each run has one exit save, kept apart from the autosaves; the next exit of that run replaces it only after the new one is fully written, and the keep-three rule of requirement 2 counts dawn autosaves only (D-05). A failed exit save shows the reason and the three choices; nothing leaves before the host chooses. A lost run writes no save (D-08).
   - Acceptance: With the save folder made unwritable, Leave shows the three choices; each does what its name says, and Retry succeeds once the folder is writable.

4. **Load list** [SAVE-02, UX-01]: The Load list on the main menu and the defeat screen shows every run and save with run name, day, result, save time, manual or autosave and compatibility, and can delete a save or a whole run after confirmation.
   - Current: No Load exists. The defeat screen offers only New run and Main menu.
   - Target: Load opens a list grouped by run, newest first. Each save row shows the six facts. The host picks a save and chooses to load it solo or hosted on the LAN. Delete asks for confirmation. Incompatible and damaged saves are listed with their reason, cannot be loaded and can be deleted.
   - Acceptance: With two runs of three saves each, the list shows six rows with correct facts; loading any row resumes that save; deleting one row removes only that file.

5. **Coherent save content** [SAVE-03]: Loading a save restores exactly the saved state of characters, inventories, corpses, work, world, waves, random state, outcome, exploration and player associations without healing, rerolls or repeated events.
   - Current: The in-memory snapshot restores these states in tests; nothing proves it through a file, and player-to-survivor associations are not kept.
   - Target: Every state listed in specification 11.1 is in the save, and a loaded run continues as the saved run would have.
   - Acceptance: A run saved mid-battle and loaded has the same health, stamina, wear, item places, corpses, paid work, wave queue and explored ground; with the same inputs it produces the same next loot and wave as the unsaved run.

6. **Failure safety** [SAVE-04]: A failed, interrupted, corrupt or unknown-content save or load reports an error with the reason and leaves every earlier save file unchanged.
   - Current: Restore checks return codes in memory; no file path exists.
   - Target: A save that fails leaves all earlier saves loadable. A load that fails shows which save and why, and returns to the list. Nothing is deleted or rewritten by a failure.
   - Acceptance: For a truncated file, a file with an unknown item definition and a write stopped half way, the error names the reason and the byte content of every earlier save is unchanged.

7. **Frozen run configuration** [SAVE-06, amended]: A save stores the complete gameplay configuration the run started with, and a loaded run uses only that stored configuration; edited configuration files apply only to new runs.
   - Current: Configuration is read from the game folder at every run start and is not in the snapshot. Specification 11.2 says the current files apply on load.
   - Target: Every value of the 16 gameplay configuration files, with the host's changes from the settings screen, is part of the run and of each save. Editing a file changes nothing in a saved run. Guests use the host run's configuration.
   - Acceptance: Start a run, save, change the day length and an item weight in the files, load: the run shows the old day length and weight. A new run shows the new ones.

8. **Save versions** [SAVE-04, SAVE-07, SAVE-08]: A save records its format version and release; a save of an older format in the same major release is converted and loaded, and a save of another major release is listed as incompatible, refused and kept.
   - Current: The codec refuses every version but its own. No file format exists.
   - Target: The first on-disk format carries a format version and the game release. The loader has a conversion step per older format of the same major release. Items whose saved layout does not fit after a conversion stay visible and extractable under specification 5.6 (no forced move, no deletion, illegal transfers refused with the item kept).
   - Acceptance: A test save of an older format in the same major release loads with all items present, including one in a layout that no longer fits, which can be taken out. A save marked with another major release is listed as incompatible with the reason, cannot be loaded, and its file is unchanged.

9. **Run settings screen** [DATA-01, SESSION-04, UX-01]: Start and Host session open a run settings screen with a run name field and a list of the zombie start night, day length, night length, stage interval and the two wave percentages with current values, each editable within its valid range before Start; on load the list is read-only.
   - Current: Start and Host begin the run at once. No value can be changed in the game.
   - Target: Both buttons open the same screen. The run name has a filled-in default and is also the LAN session name. The list shows the configuration fields of three groups with the values from the files: the first night with a scheduled attack, the day and night lengths, and the zombie pressure fields: the days between stages, one percentage for the regular night waves and one for the retaliation waves (D-01). Each percentage scales that count in every stage; the numbers per stage stay in the file. The host may change them and press Start; a hosted session becomes visible on the LAN only then. When a save is loaded the same list shows the run's stored values and cannot be edited.
   - Acceptance: Set the start night to 4 and Start: no scheduled attack comes on nights 1 to 3 and one comes on night 4. Load that run: the list shows 4 and no field accepts input. A changed wave percentage scales that wave count in every stage, and a scaled count passes the same checks as the file field.

10. **Configuration errors on screen** [DATA-03]: Invalid configuration or an invalid value on the settings screen is rejected before start or load with the file, field, value and reason shown on screen.
    - Current: The player sees "Could not start the scene…"; many errors name only the field.
    - Target: Every configuration error names all four parts on the host's screen, and the run does not start. A value on the settings screen passes the same checks as its file field, including field relationships. No invalid value is replaced by a built-in default.
    - Acceptance: For one broken value in each of the 16 gameplay files, Start shows the file, field, value and reason and stays on the screen. A start night of 0 typed on the screen is refused with the same four parts.

11. **Complete, documented configuration** [DATA-01, DATA-02]: Every shipped configuration file is read by the game or removed, and every field has a documented purpose, unit, default, range and relationships.
    - Current: `session-save.json`, `presentation.json` and most of `local-preferences.json` are not read; `session-save.json` names save version 1 while the codec uses 2. Timeouts are fixed in code.
    - Target: The connection timeouts, join timeout, participant limit and autosave count come from the session file. No shipped file or field is unread. `docs/content/fields.md` covers every field.
    - Acceptance: A test fails when a shipped configuration field is not read or has no entry with all five parts in the field documentation. Changing the autosave count to 2 in the file gives two kept autosaves in a new run.

12. **LAN list and manual address** [SESSION-01]: The LAN list shows session name, host, participant count out of four, in progress, and compatibility or join status, and a manual address can be entered.
    - Current: The row lacks the in-progress state; compatibility ignores configuration.
    - Target: Each row shows the five facts. An incompatible or full session is shown with its reason and cannot be joined. A manual address gives the same feedback.
    - Acceptance: A guest sees a running session with its name, host, "1/4", in progress and joinable; a session of another protocol version shows "incompatible" with the reason and Join does nothing.

13. **Late join** [SESSION-02, SESSION-03]: A late joiner receives the full current state, then controls a random eligible survivor or spectates when none is free, and creates no survivors or supplies, while existing participants keep playing.
    - Current: A joiner gets the lowest free survivor and is refused when none is free.
    - Target: The survivor is chosen at random among the eligible ones. With none free the joiner becomes a spectator. Control starts only after the joiner holds the current time, camp, portals, jobs, inventories, corpses, exploration and attack state.
    - Acceptance: Before and after a join the counts of survivors, money, food and arrows in the run are equal. With no free survivor the joiner spectates. The host's clock advances during the join.

14. **Guest leave and reconnect** [SESSION-05]: A departing guest's survivor returns to NPC control with its belongings and remembered role, and the same player reconnecting, also after save and load, gets the same survivor only if it is alive and not controlled.
    - Current: The survivor stays uncontrolled with its data; no link to the player is kept.
    - Target: The survivor works again under its remembered role. The run and its saves remember which survivor each player last controlled. A returning player gets that survivor when it is alive and free; otherwise a random eligible survivor or the spectator view.
    - Acceptance: A guest leaves and returns: same survivor, same items. The same after the host saved and loaded in between. If the survivor died or another player controls it, the guest gets another survivor or spectates, and no survivor has two controllers.

15. **Host-only session controls** [SESSION-04]: Only the host can save, load, close the session or set run values; guests have equal camp permissions and their save, load or settings requests are rejected.
    - Current: No save or settings action exists; camp permissions are already equal.
    - Target: A guest's in-run menu has no Save. A save, load or settings request sent by a guest is rejected by the host and changes nothing.
    - Acceptance: A crafted guest request for each of the three actions is rejected and writes no file; a guest can still recruit, buy and assign jobs.

16. **Host departure and loss** [SESSION-06]: When the host leaves or the connection is lost, every guest sees a message naming the cause and returns to the main menu, and the host can load the last successful save.
    - Current: The two messages exist; nothing can be recovered.
    - Target: A normal host exit saves first (requirement 3). After a lost host the last successful save of the run is in the host's Load list.
    - Acceptance: The host process is killed after a dawn: the guest sees the lost-connection message and the menu; the restarted host loads the dawn autosave.

17. **Join compatibility** [SESSION-01]: A join with a different protocol, content or run configuration identity is refused with the reason before any control is granted.
    - Current: Protocol and a fixed content string are checked on every message.
    - Target: The check also covers the game release and content the host run needs. A refused guest reads which part differs; the host's run is unaffected.
    - Acceptance: A guest build with a changed content identity is refused with a reason that names content, gains no control, and the host's roster is unchanged.

18. **Dawn events once** [WORLD-04]: Each daily dawn event is applied exactly once per day, including when a save, a load or a late join happens at dawn.
    - Current: The clock records processed dawn events per day in memory; not proven through a file or a join at dawn.
    - Target: No refill, wildlife batch, wave schedule step or other daily event happens twice or is skipped across save, load and late join.
    - Acceptance: A run saved in the dawn step, loaded, and joined by a guest in the next dawn step has plant stock, wildlife and wave schedule equal to an uninterrupted run with the same inputs.

19. **Shared map knowledge** [WORLD-06, UX-03]: Explored ground, known portals, defenses and teammate identity on the minimap and expanded map are shared, survive save, load and late join, and never show threats in unexplored ground, also to spectators.
    - Current: Explored ground is shared and in the snapshot; survival through a save file and a late join is not proven.
    - Target: Each player has an own camera. All see the same explored ground with named teammates. A loaded run and a late joiner show exactly what was explored before.
    - Acceptance: After a save and load, and for a late joiner, the explored spans equal the host's. A zombie or portal in unexplored ground appears on no player's or spectator's map.

20. **Play continues** [WORLD-07]: The world keeps running in solo and LAN play while an inventory, menu, save or the victory card is open.
    - Current: Menus do not pause; saving does not exist.
    - Target: No surface of this phase pauses the world, in solo play too.
    - Acceptance: With each of inventory, in-run menu, settings pages, a running save and the victory card open, the game clock advances and a zombie can damage the player's survivor.

21. **Panel input rules** [UX-02]: An open panel consumes its input, Escape closes the top panel before the in-run menu opens, overlapping targets show a selector, and a panel closes when access to its target is lost.
    - Current: Delivered for the inventory, camp and campaign windows; the new save, load and settings surfaces do not exist.
    - Target: The rules of specification 13.1 hold for every surface, old and new. A click on a panel never attacks or buys behind it. Closing a panel never drops a dragged item.
    - Acceptance: With each panel open, a click on it changes no world state; Escape closes panels one by one, then opens the in-run menu; two targets in reach give a selector.

22. **Complete screens** [UX-01, UX-05]: Every screen of specification 13.1 exists with its listed information and actions and has no clipped or unreachable control at 1280x720 and 1920x1080.
    - Current: Missing: Load on the main menu and defeat screen, Save, a Settings entry, the run settings screen. The rest was delivered in Phases 6 to 8.
    - Target: The main menu has New run (solo and hosted), LAN list, manual join, Load, Settings (Sound and Controls) and Quit. Every row of the 13.1 table as amended is present.
    - Acceptance: A check of every 13.1 surface at both window sizes finds each listed fact and action, and no control outside the window or under another.

23. **Independent player preferences** [DATA-04, UX-04]: Sound and key binding preferences are stored per player profile, are not changed by host settings or saves, and bindings can be reset to defaults without losing an essential action.
    - Current: Delivered per computer, not per profile (17.5, 17.10; corrected by U-14).
    - Target: Each profile has its own sound and key settings; the present settings are copied to each profile when it first needs them. Loading a save or joining a host changes no local preference.
    - Acceptance: Two profiles keep different volumes and bindings; after loading a save made under the other profile each keeps its own; Reset restores every default.

24. **English text catalog** [UX-07]: Every player-facing text comes from the English catalog and each layout fits the longer replacement strings.
    - Current: Main menu, in-run menu and connection messages are text in code.
    - Target: All text of old and new screens is in `en.json` with an entry in `expanded.json`. No gameplay text exists only inside a picture.
    - Acceptance: A test finds no player-facing text literal outside the catalog; with the expanded catalog no text on any screen is clipped at either window size.

25. **Visible critical warnings** [UX-06]: Damage, approaching night and disconnection warnings are visible when sound is muted and when a panel is open. Retaliation has no warning (specification 17.7 and A-46; U-03).
    - Current: Sounds and warnings were delivered per feature; not proven together with muted sound.
    - Target: Each of the three warnings shows on screen with master volume 0 and with any panel open. A destroyed portal shows no message. The required effects and ambience play in a run.
    - Acceptance: With sound muted and the inventory open, each of the three events shows its warning, and a destroyed portal shows none.

26. **Phase 9 rendered asset cases**: The rendered asset cases assigned to Phase 9 in the asset handoff pass.
    - Current: Assigned by `04-HANDOFF.md`, not run for this phase.
    - Target: Each assigned case has a pass in the kept inspection hub.
    - Acceptance: The selected-set run lists every Phase 9 handoff case with a pass.

27. **Documents follow the decisions**: The 0.1 specification, REQUIREMENTS.md and ROADMAP.md state the frozen configuration, no display settings, listening in Phase 10 and the dropped 150% item.
    - Current: Section 11.2, SAVE-06 and scenario A-42 say current files apply on load; 13.2 and UX-05 propose window mode, resolution and interface scale; the roadmap gives Phase 9 the 95 listening verdicts and the 150% inventory fit, and cites "section 4" for the grace count.
    - Target: A dated amendment in section 17 and matching edits of SAVE-06, SAVE-07, SAVE-08, UX-05, A-42, A-43 and A-46; the roadmap moves the listening verdicts to Phase 10, removes the 150% item and cites sections 3.2 and 12.2.
    - Acceptance: The documents contain these statements, no document still requires an interface scale or files applied on load, and the documentation checks pass with re-pinned checksums.

## Boundaries

**In scope:**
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

**Out of scope:**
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

## Constraints

- The phase consolidates delivered foundations: it does not introduce stable identities, serialization, item ownership or input handling for the first time (roadmap delivery boundary). It builds on the existing snapshot and its restore checks.
- Saves and preferences live in the player's user data folder; the run name is free text of 1 to 40 characters and two runs may share a name.
- Gameplay must not depend on LAN addresses or a discovery service (specification 10.4).
- Random state keeps the pinned `dotnet-10.0.15/next-int64-v1` contract so a loaded run does not reroll.
- Proof runs on the development Windows PC at 1280x720 with a host and one guest for game-window LAN cases; tests follow the fresh-clone rule.
- Editing the 0.1 specification or the game documentation needs the stored checksums re-pinned.
- The inspection hub stays.

## Acceptance Criteria

- [ ] Save in the host's in-run menu writes a loadable save while the clock advances for host and guest
- [ ] Each dawn writes one autosave; a run keeps exactly its newest three autosaves and all manual saves
- [ ] Leave and Quit save first; a failed exit save offers Retry, Return to play and Leave without saving, and each works
- [ ] The Load list on the main menu and the defeat screen shows run name, day, result, save time, manual or autosave and compatibility for every save
- [ ] Any listed compatible save loads solo and hosted
- [ ] Delete removes one save or one whole run only after confirmation
- [ ] A save made mid-battle loads with equal health, stamina, wear, item places, corpses, paid work, wave queue and explored ground
- [ ] A loaded run produces the same next loot and wave as the unsaved run with the same inputs
- [ ] A truncated save, a save with an unknown definition and a half-written save each give an error with the reason and leave earlier saves byte-identical
- [ ] A loaded run uses the configuration stored in its save after the files were edited; a new run uses the edited files
- [ ] An older-format save of the same major release loads, and an item in a layout that no longer fits can be taken out
- [ ] A save of another major release is listed as incompatible, cannot be loaded and is unchanged
- [ ] Start and Host session both open the run settings screen with run name and the three value groups showing the file values
- [ ] A start night of 4 set on the screen gives the first scheduled attack on night 4
- [ ] On load the settings list shows the stored values and accepts no input
- [ ] One broken value in each gameplay configuration file is reported on screen with file, field, value and reason, and the run does not start
- [ ] A test fails for a shipped configuration field that is unread or undocumented
- [ ] Timeouts, participant limit and autosave count are read from the session configuration file
- [ ] A LAN list row shows session name, host, count out of four, in progress and join status
- [ ] An incompatible session shows its reason and cannot be joined, from the list and by manual address
- [ ] A late join changes no count of survivors, money, food or arrows, and the host's clock advances during it
- [ ] A late joiner with no free survivor becomes a spectator
- [ ] A returning guest gets the same survivor with the same items, also after a save and load in between
- [ ] A returning guest whose survivor is dead or controlled gets another survivor or spectates; no survivor has two controllers
- [ ] A guest's save, load and settings requests are rejected and write nothing; guest camp actions still work
- [ ] After the host process is killed the guest sees the lost-connection message and the main menu, and the host can load the last successful save
- [ ] A guest with a different content identity is refused with a reason before any control
- [ ] A run saved at dawn, loaded, and joined at the next dawn has the same plant stock, wildlife and wave schedule as an uninterrupted run
- [ ] Explored spans are equal for host, loaded run and late joiner; nothing in unexplored ground shows on any map, including a spectator's
- [ ] With each of inventory, in-run menu, settings pages, a running save and the victory card open, the clock advances and the survivor can be damaged
- [ ] A click on any open panel changes no world state; Escape closes panels one at a time before the in-run menu opens
- [ ] Every 13.1 surface as amended shows its listed facts and actions with no clipped or covered control at 1280x720 and 1920x1080
- [ ] Two profiles keep separate volumes and bindings through loading saves and joining hosts; Reset restores all default bindings
- [ ] No player-facing text literal exists outside the English catalog, and no text is clipped with the expanded catalog
- [ ] With sound muted and the inventory open, damage, approaching night and disconnection each show a warning, and a destroyed portal shows none
- [ ] Every Phase 9 handoff asset case has a pass
- [ ] The 0.1 specification, REQUIREMENTS.md and ROADMAP.md carry the 2026-12-28 decisions and the documentation checks pass

Edge criteria (from the edge check):

- [ ] E-01 (R1): A save in the first second of day 1 is valid and loads
- [ ] E-02 (R1): Two manual saves in a row give two separate saves, both loadable
- [ ] E-03 (R1): A save requested while another runs is refused with "Saving in progress"; a dawn autosave due during a manual save runs right after it
- [ ] E-04 (R2): The oldest autosave is removed only after the fourth is fully written
- [ ] E-05 (R2): A run with fewer than three autosaves removes none
- [ ] E-06 (R2): The oldest autosave is chosen by the save's sequence in the run, not by the computer clock
- [ ] E-07 (R3): Retry can be chosen repeatedly; each failure returns to the same three choices
- [ ] E-08 (R3): Guests are disconnected only after the exit save succeeded or the host chose to leave without saving; closing the window takes the same path
- [ ] E-09 (R4): With no saves the list shows "No saved runs" and nothing can be loaded
- [ ] E-10 (R4): A run name with non-Latin letters is listed as typed; two runs with the same name are listed apart
- [ ] E-11 (R4): Saves are listed newest first; equal times are ordered by sequence
- [ ] E-12 (R4): Deleting a save whose file is already gone removes the row without an error
- [ ] E-13 (R4): One unreadable file is listed as damaged and the other saves are still listed
- [ ] E-14 (R5): A run with an empty stash, no corpses and no guests saves and loads
- [ ] E-15 (R5): Display names and run names with non-Latin letters are equal after load
- [ ] E-16 (R5): Load, save, load again gives the same state as the first load
- [ ] E-17 (R5): A save taken during item transfers holds each item exactly once
- [ ] E-18 (R6): An empty (zero-length) save file is listed as damaged and refused
- [ ] E-19 (R6): Loading a damaged save twice gives the same error and changes no file
- [ ] E-20 (R6): After the game process is killed during a save, every earlier save loads and no partly written file is listed as valid (held-out test)
- [ ] E-21 (R7): Loading the same save twice after file edits gives the same stored values both times
- [ ] E-22 (R8): Loading an older-format save does not change its file; a second load gives the same result
- [ ] E-23 (R9): Each value accepts its smallest and largest allowed value and refuses one step outside
- [ ] E-24 (R9): An empty run name or an empty number field disables Start and shows the reason
- [ ] E-25 (R9): The run name accepts 1 to 40 characters after trimming spaces and refuses 41
- [ ] E-26 (R11): A missing or empty configuration file is refused with its file name
- [ ] E-27 (R12): A session with 4 of 4 shows "Full" and refuses a fifth player; 3 of 4 can be joined
- [ ] E-28 (R12): Two sessions with the same name are both listed and told apart by host address
- [ ] E-29 (R12): With no session found the list says so and the manual address still works; an empty address is refused with a reason
- [ ] E-30 (R12): A session name of 40 non-Latin characters is shown whole
- [ ] E-31 (R12): The list order is the same on every refresh while the sessions do not change
- [ ] E-32 (R13): Two players joining in the same moment never get the same survivor
- [ ] E-33 (R14): Leaving and returning three times gives the same survivor with unchanged belongings each time
- [ ] E-34 (R14): A player returning while another join is taking the survivor gets a different survivor or spectates
- [ ] E-35 (R15): A repeated guest save request is rejected every time
- [ ] E-36 (R16): A run that was never saved leaves nothing in the Load list after host loss, and no error
- [ ] E-37 (R16): A guest sees the host-loss message once
- [ ] E-38 (R16): A guest who was still joining when the host was lost gets the same message and the menu
- [ ] E-39 (R17): The refusal reason names the part that differs (protocol, release or content)
- [ ] E-40 (R18): A save captured in the dawn step loads with that day's events done and none repeated
- [ ] E-41 (R18): Loading the same dawn save twice gives the same day state
- [ ] E-42 (R18): A late join during the dawn step repeats no dawn event
- [ ] E-43 (R19): Walking over explored ground again changes no explored span
- [ ] E-44 (R19): Ground explored by two players in the same moment is all recorded
- [ ] E-45 (R20): While the host has a menu open and a guest fights, both clocks advance equally
- [ ] E-46 (R21): Two targets at exactly the same distance both appear in the selector, in a fixed order
- [ ] E-47 (R21): Escape with no panel open opens the in-run menu
- [ ] E-48 (R21): The selector order does not change while the targets do not change
- [ ] E-49 (R22): Every list screen shows a text when its list is empty
- [ ] E-50 (R23): Two profiles on one computer keep separate sound and binding files
- [ ] E-51 (R24): A missing catalog key fails the catalog test and never shows as empty text
- [ ] E-52 (R24): The catalog is read as UTF-8 and non-Latin replacement strings show correctly
- [ ] E-53 (R25): With master volume 0 each of the three warnings is shown

Negative criteria (from the must-not check):

- [ ] N-01: No save file contains a network address of any player
- [ ] N-02: No message shown to a guest contains a file or folder path of the host

## Edge Coverage

**Coverage:** 53/53 applicable edges resolved · 0 unresolved (33 of the 86 proposed rows dismissed with a reason)

| Category | Requirement | Status | Resolution / Reason |
|----------|-------------|--------|---------------------|
| adjacency | R1 | ⛔ dismissed | A manual save compares or joins no two things; timing overlap is the concurrency row |
| empty | R1 | ✅ covered | E-01 |
| ordering | R1 | ⛔ dismissed | One save is one output; nothing is ordered |
| idempotency | R1 | ✅ covered | E-02 |
| concurrency | R1 | ✅ covered | E-03 |
| adjacency | R2 | ✅ covered | E-04 |
| empty | R2 | ✅ covered | E-05 |
| ordering | R2 | ✅ covered | E-06 |
| idempotency | R3 | ✅ covered | E-07 |
| concurrency | R3 | ✅ covered | E-08 |
| adjacency | R4 | ⛔ dismissed | Equal entries are covered by the ordering row (E-11) and same names by E-10 |
| empty | R4 | ✅ covered | E-09 |
| encoding | R4 | ✅ covered | E-10 |
| ordering | R4 | ✅ covered | E-11 |
| idempotency | R4 | ✅ covered | E-12 |
| concurrency | R4 | ✅ covered | E-13 |
| empty | R5 | ✅ covered | E-14 |
| encoding | R5 | ✅ covered | E-15 |
| idempotency | R5 | ✅ covered | E-16 |
| concurrency | R5 | ✅ covered | E-17 |
| adjacency | R6 | ⛔ dismissed | A failure report has no neighbouring or equal values |
| empty | R6 | ✅ covered | E-18 |
| ordering | R6 | ⛔ dismissed | One error for one operation; nothing is ordered |
| idempotency | R6 | ✅ covered | E-19 |
| concurrency | R6 | 🧪 backstop | E-20, held-out edge test for plan-phase: process killed during a save |
| idempotency | R7 | ✅ covered | E-21 |
| concurrency | R7 | ⛔ dismissed | The configuration is read once at run start on one path; a save interrupted while writing it is E-20 |
| idempotency | R8 | ✅ covered | E-22 |
| concurrency | R8 | ⛔ dismissed | Conversion happens inside one load; an interrupted write is E-20 |
| adjacency | R9 | ✅ covered | E-23 |
| empty | R9 | ✅ covered | E-24 |
| encoding | R9 | ✅ covered | E-25 |
| ordering | R9 | ⛔ dismissed | The list has a fixed authored order |
| concurrency | R10 | ⛔ dismissed | Validation runs once before start or load, with no second actor |
| adjacency | R11 | ⛔ dismissed | A documentation and reading rule; no ranges meet |
| empty | R11 | ✅ covered | E-26 |
| ordering | R11 | ⛔ dismissed | The order of files and fields carries no meaning |
| concurrency | R11 | ⛔ dismissed | Files are read once at run start |
| boundary | R12 | ✅ covered | E-27 |
| adjacency | R12 | ✅ covered | E-28 |
| empty | R12 | ✅ covered | E-29 |
| encoding | R12 | ✅ covered | E-30 |
| ordering | R12 | ✅ covered | E-31 |
| precision | R12 | ⛔ dismissed | Only whole participant counts are shown |
| unclassified | R13 | ✅ covered | E-32, and the spectator criterion above |
| idempotency | R14 | ✅ covered | E-33 |
| concurrency | R14 | ✅ covered | E-34 |
| adjacency | R15 | ⛔ dismissed | A permission rule; nothing touches or is equal |
| empty | R15 | ⛔ dismissed | A request is either sent or not; there is no empty form with meaning |
| ordering | R15 | ⛔ dismissed | Each request is judged alone |
| idempotency | R15 | ✅ covered | E-35 |
| concurrency | R15 | ⛔ dismissed | A rejected request changes nothing; overlapping host saves are E-03 |
| adjacency | R16 | ⛔ dismissed | No ranges or equal values in a session end |
| empty | R16 | ✅ covered | E-36 |
| encoding | R16 | ⛔ dismissed | The messages are fixed catalog text, covered by R24 |
| ordering | R16 | ⛔ dismissed | All guests get the same message; the order of delivery has no effect |
| idempotency | R16 | ✅ covered | E-37 |
| concurrency | R16 | ✅ covered | E-38 |
| unclassified | R17 | ✅ covered | E-39 |
| adjacency | R18 | ✅ covered | E-40 |
| empty | R18 | ⛔ dismissed | Every day has its dawn events; a day without any does not exist |
| ordering | R18 | ⛔ dismissed | The order of the dawn events was fixed in Phase 7 and is not changed here |
| idempotency | R18 | ✅ covered | E-41 |
| concurrency | R18 | ✅ covered | E-42 |
| idempotency | R19 | ✅ covered | E-43 |
| concurrency | R19 | ✅ covered | E-44 |
| idempotency | R20 | ⛔ dismissed | Opening a panel twice is the same open state; nothing accumulates |
| concurrency | R20 | ✅ covered | E-45 |
| adjacency | R21 | ✅ covered | E-46 |
| empty | R21 | ✅ covered | E-47 |
| ordering | R21 | ✅ covered | E-48 |
| adjacency | R22 | ⛔ dismissed | Covered controls are already part of the requirement's own acceptance |
| empty | R22 | ✅ covered | E-49 |
| ordering | R22 | ⛔ dismissed | The screens have fixed authored layouts |
| unclassified | R23 | ✅ covered | E-50 |
| adjacency | R24 | ⛔ dismissed | Text fit is the requirement's own acceptance; no equal values meet |
| empty | R24 | ✅ covered | E-51 |
| encoding | R24 | ✅ covered | E-52 |
| ordering | R24 | ⛔ dismissed | Catalog entries are found by key; their order has no meaning |
| unclassified | R25 | ✅ covered | E-53 |
| unclassified | R26 | ⛔ dismissed | Each handoff case carries its own pass rule in 04-HANDOFF.md; this requirement adds none |
| boundary | R27 | ⛔ dismissed | Document edits; no running behaviour and no limits |
| adjacency | R27 | ⛔ dismissed | Document edits; no running behaviour |
| empty | R27 | ⛔ dismissed | Document edits; no input |
| ordering | R27 | ⛔ dismissed | Document edits; no ordered output |
| precision | R27 | ⛔ dismissed | Document edits; no numbers are computed |

The same edges in the form that the edge check of the tests reads:

| Edge | Category | Requirement | Status | Criterion |
| --- | --- | --- | --- | --- |
| E001 | empty | R01 | resolved | A save in the first second of day 1 is valid and loads |
| E002 | idempotency | R01 | resolved | Two manual saves in a row give two separate saves, both loadable |
| E003 | concurrency | R01 | resolved | A save requested while another runs is refused with "Saving in progress"; a dawn autosave due during a manual save runs right after it |
| E004 | adjacency | R02 | resolved | The oldest autosave is removed only after the fourth is fully written |
| E005 | empty | R02 | resolved | A run with fewer than three autosaves removes none |
| E006 | ordering | R02 | resolved | The oldest autosave is chosen by the save's sequence in the run, not by the computer clock |
| E007 | idempotency | R03 | resolved | Retry can be chosen repeatedly; each failure returns to the same three choices |
| E008 | concurrency | R03 | resolved | Guests are disconnected only after the exit save succeeded or the host chose to leave without saving; closing the window takes the same path |
| E009 | empty | R04 | resolved | With no saves the list shows "No saved runs" and nothing can be loaded |
| E010 | encoding | R04 | resolved | A run name with non-Latin letters is listed as typed; two runs with the same name are listed apart |
| E011 | ordering | R04 | resolved | Saves are listed newest first; equal times are ordered by sequence |
| E012 | idempotency | R04 | resolved | Deleting a save whose file is already gone removes the row without an error |
| E013 | concurrency | R04 | resolved | One unreadable file is listed as damaged and the other saves are still listed |
| E014 | empty | R05 | resolved | A run with an empty stash, no corpses and no guests saves and loads |
| E015 | encoding | R05 | resolved | Display names and run names with non-Latin letters are equal after load |
| E016 | idempotency | R05 | resolved | Load, save, load again gives the same state as the first load |
| E017 | concurrency | R05 | resolved | A save taken during item transfers holds each item exactly once |
| E018 | empty | R06 | resolved | An empty (zero-length) save file is listed as damaged and refused |
| E019 | idempotency | R06 | resolved | Loading a damaged save twice gives the same error and changes no file |
| E020 | concurrency | R06 | resolved | After the game process is killed during a save, every earlier save loads and no partly written file is listed as valid (held-out test) |
| E021 | idempotency | R07 | resolved | Loading the same save twice after file edits gives the same stored values both times |
| E022 | idempotency | R08 | resolved | Loading an older-format save does not change its file; a second load gives the same result |
| E023 | adjacency | R09 | resolved | Each value accepts its smallest and largest allowed value and refuses one step outside |
| E024 | empty | R09 | resolved | An empty run name or an empty number field disables Start and shows the reason |
| E025 | encoding | R09 | resolved | The run name accepts 1 to 40 characters after trimming spaces and refuses 41 |
| E026 | empty | R11 | resolved | A missing or empty configuration file is refused with its file name |
| E027 | boundary | R12 | resolved | A session with 4 of 4 shows "Full" and refuses a fifth player; 3 of 4 can be joined |
| E028 | adjacency | R12 | resolved | Two sessions with the same name are both listed and told apart by host address |
| E029 | empty | R12 | resolved | With no session found the list says so and the manual address still works; an empty address is refused with a reason |
| E030 | encoding | R12 | resolved | A session name of 40 non-Latin characters is shown whole |
| E031 | ordering | R12 | resolved | The list order is the same on every refresh while the sessions do not change |
| E032 | unclassified | R13 | resolved | Two players joining in the same moment never get the same survivor |
| E033 | idempotency | R14 | resolved | Leaving and returning three times gives the same survivor with unchanged belongings each time |
| E034 | concurrency | R14 | resolved | A player returning while another join is taking the survivor gets a different survivor or spectates |
| E035 | idempotency | R15 | resolved | A repeated guest save request is rejected every time |
| E036 | empty | R16 | resolved | A run that was never saved leaves nothing in the Load list after host loss, and no error |
| E037 | idempotency | R16 | resolved | A guest sees the host-loss message once |
| E038 | concurrency | R16 | resolved | A guest who was still joining when the host was lost gets the same message and the menu |
| E039 | unclassified | R17 | resolved | The refusal reason names the part that differs (protocol, release or content) |
| E040 | adjacency | R18 | resolved | A save captured in the dawn step loads with that day's events done and none repeated |
| E041 | idempotency | R18 | resolved | Loading the same dawn save twice gives the same day state |
| E042 | concurrency | R18 | resolved | A late join during the dawn step repeats no dawn event |
| E043 | idempotency | R19 | resolved | Walking over explored ground again changes no explored span |
| E044 | concurrency | R19 | resolved | Ground explored by two players in the same moment is all recorded |
| E045 | concurrency | R20 | resolved | While the host has a menu open and a guest fights, both clocks advance equally |
| E046 | adjacency | R21 | resolved | Two targets at exactly the same distance both appear in the selector, in a fixed order |
| E047 | empty | R21 | resolved | Escape with no panel open opens the in-run menu |
| E048 | ordering | R21 | resolved | The selector order does not change while the targets do not change |
| E049 | empty | R22 | resolved | Every list screen shows a text when its list is empty |
| E050 | unclassified | R23 | resolved | Two profiles on one computer keep separate sound and binding files |
| E051 | empty | R24 | resolved | A missing catalog key fails the catalog test and never shows as empty text |
| E052 | encoding | R24 | resolved | The catalog is read as UTF-8 and non-Latin replacement strings show correctly |
| E053 | unclassified | R25 | resolved | With master volume 0 each of the three warnings is shown |

## Prohibitions (must-NOT)

**Coverage:** 2/2 applicable prohibitions resolved · 0 unresolved (2 more dismissed with a reason)

| Prohibition (must-NOT statement) | Requirement | Status | Verification / Reason |
|----------------------------------|-------------|--------|------------------------|
| A save MUST NOT store a network address of any player; players are known by profile ID and display name only | R5, R14 | resolved | verification: test (N-01; no wired check named yet) |
| A message shown to a guest MUST NOT contain a file or folder path of the host | R10, R16, R17 | resolved | verification: test (N-02; no wired check named yet) |
| The game MUST NOT send data to a computer outside the local network | R12 | dismissed | The creator did not select it on 2026-12-28; the 0.1 specification already excludes accounts and outside services |
| Settings and configuration MUST NOT allow more than four players, switch off ownership rules, or replace an invalid value silently | R9, R10, R11 | dismissed | The creator did not select it on 2026-12-28; specification 12.1 and 12.3 and requirement 10 already demand it |

Canon items not listed here: a run name used in a file path (path traversal) and malformed save input belong to `/gsd-secure-phase`.

## Ambiguity Report

| Dimension          | Score | Min  | Status | Notes                              |
|--------------------|-------|------|--------|------------------------------------|
| Goal Clarity       | 0.93  | 0.75 | ✓      | Save, resume, sessions, screens; frozen configuration decided |
| Boundary Clarity   | 0.92  | 0.70 | ✓      | 14 explicit exclusions, most by creator decision |
| Constraint Clarity | 0.84  | 0.65 | ✓      | No timing limit by decision; proof platform fixed |
| Acceptance Criteria| 0.84  | 0.70 | ✓      | 37 criteria, 53 edge criteria, 2 negative criteria |
| **Ambiguity**      | 0.11  | ≤0.20| ✓      |                                    |

Status: ✓ = met minimum, ⚠ = below minimum (planner treats as assumption)

Assumptions for discuss-phase to settle (settled on 2026-12-28 in `09-CONTEXT.md` by D-01, D-06 and D-05, in this order):

- The exact configuration fields behind "zombie pressure" on the settings screen. The requirement names the existing fields for the stage interval and the regular and retaliation wave counts; whether per-stage counts are shown one by one or through fewer controls is open.
- What "major release" is for the save format before 1.0. The requirement needs one stated rule; the rule itself is open.
- Whether a normal exit save counts as an autosave for the keep-three rule or is kept apart.

## Interview Log

| Round | Perspective    | Question summary         | Decision locked                    |
|-------|----------------|-------------------------|------------------------------------|
| 1     | Researcher     | Which values on the host screen? | A curated key list, not every value |
| 1     | Researcher     | Settings list on load? | Shown, read-only |
| 1     | Researcher     | The 95 listening verdicts? | All moved to Phase 10; no list in Phase 9 |
| 2     | Simplifier     | Groups on the list beside the start night? | Time and zombie pressure; not run setup, not prices |
| 2     | Simplifier     | Waiting lobby or settings then start? | Settings, then start; guests join a running game |
| 2     | Researcher     | Where do changed values live? | In the run only |
| 3     | Boundary Keeper| Saved value or current files on load? | "New game started with chosen settings. When config changed - only apply to new games" |
| 3     | Boundary Keeper| Saves of another format version? | Older saves are supported; breaking changes allowed in major releases |
| 3     | Boundary Keeper| Linux and four-player proof? | Later phases (10 and 11) |
| 4     | Failure Analyst| How far does the freeze go? | The whole configuration is frozen in the save; 11.2, SAVE-06 and A-42 are amended |
| 5     | Seed Closer    | Screens at 150% scale? | No scale setting at all; the present stretching stays |
| 5     | Seed Closer    | Limit on the save pause? | No limit in Phase 9 |
| 5     | Seed Closer    | Where to load from? | Main menu and defeat screen |
| 5     | Seed Closer    | Display settings without scale? | None |
| 6     | Seed Closer    | Solo and hosted runs? | One run, loadable either way |
| 6     | Seed Closer    | Names? | The run is named by the host; saves are labelled automatically |
| 6     | Seed Closer    | Deleting saves? | Yes, with confirmation |
| 5.5   | Edge check     | Main edge rules | Accepted: one save at a time, shared run names allowed, 1–40 characters, dawn save repeats nothing, fifth player refused |
| 5.6   | Must-not check | Which must-not rules? | No network addresses in saves; no host paths shown to guests |

---

*Phase: 09-persistence-and-complete-player-experience*
*Spec created: 2026-12-28*
*Next step: /gsd-discuss-phase 9 — implementation decisions (how to build what's specified above)*
