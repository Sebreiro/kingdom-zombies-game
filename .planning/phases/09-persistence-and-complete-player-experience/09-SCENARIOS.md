# Phase 9 saved scenarios

The [specification](09-SPEC.md) defines what saves, settings and sessions do. These scenarios show it in the running game. A fact with an exact limit is proven by a pure test; a scenario shows that the finished game follows the same rule. The [outline](09-PLAN-OUTLINE.md) says which plan builds which part.

Run a finished row with the shared checker, for example `node src/godot-game/tools/game-tests/check.cjs --case ID`. The rows with `headless` in their ID open no window. The others open one or two and need the free desktop. A row that is still planned cannot be selected: the checker answers `SELECTION_PLANNED`.

## Shared terms

Host time, near step, far step and complete record mean the same as on the [page of Phase 8](../08-zombie-campaign-and-outcomes/08-SCENARIOS.md#shared-terms).

| Term | Meaning |
| --- | --- |
| Save folder | `saves` in the profile folder of a role, so `profiles/<role>/saves` in the folder of the group. `savesOf` names it. The game makes it with the first save |
| Named save | A save that a row takes by run ID, kind and sequence. No row takes the save that happens to be selected, because dawn and exit saves come in between |
| Hashes | SHA-256 of each file in the save folder. "Unchanged" means that every noted hash is equal and that no file is gone |
| Known addresses | `127.0.0.1` and the same with the port of the row. All players of a test use them, so the rule for addresses has no exception for them |

## Setups and actions for tests

They exist only in a debug build and only in the owned folder of a test run.

| Name | What it gives |
| --- | --- |
| Start | Every driver starts a run with `startRun` of [run-start.cjs](../../../src/godot-game/tools/lan-checks/run-start.cjs). It presses New solo run or New hosted run and, when the settings of the run open, Start there. It never tries twice |
| Load | `loadRun` of [persistence-session.cjs](../../../src/godot-game/tests/scenarios/persistence-session.cjs) loads a named save from the open Load screen: it selects the save, presses Load solo or Load hosted, waits for the locked settings and presses Start there, each once. A form that is not locked is an error |
| Expected engine error | A case that makes the engine fail on purpose names each line in `expectedErrors` of its process before. Each name stands for exactly one line. Every other error still fails the row, and so does a named line that never comes |
| Action `fixture-step` | Moves a run by 1 to 180,000 ms. It works in each run of a solo player or a host, also in an ordinary or a loaded one. A guest is refused. All other fixture actions of Phase 8 still need a run that a fixture started |
| Action `fixture-hold` | `{action: "fixture-hold", Held}` stops the time of the frames for the run, or lets it go on. `holdTime` sends it. While it stands, only `fixture-step` moves the world, so two runs can take exactly the same steps. The game keeps it over the end of a run, so the row lets the time go on at its end, also after an error |
| Action `text` | `{action: "text", control, text}` writes a text into a named field, which tells its change as if a player typed. `fill` sends it. A field that is missing, hidden or not editable fails with `DRIVER_CONTROL` and its name. It works with and without a window |
| Action `close-window` | `{action: "close-window"}` does what the engine does when a player presses the cross of the window. `closeWindow` sends it as the last request and waits until the process has ended with code 0. A row that expects the game to go on sends it like any other action |

## End and new start of a process

[persistence-session.cjs](../../../src/godot-game/tests/scenarios/persistence-session.cjs) holds these steps for all rows.

| Step | What it does |
| --- | --- |
| `restart` | Leaves an open run, ends the process with the ordinary Quit within 10 s and exit code 0, and starts the role again |
| `gone` | Waits until a process that was asked to end has ended within 10 s with exit code 0, and takes it out of the running ones. `restart` and `closeWindow` use it, and a guest that leaves a row early ends with it |
| `lose` | Kills the process on purpose, like a crash or a power cut. `terminal.cjs` accepts a kill only from a case that it names, so the plan of such a row adds its case there |
| `again` | Starts a role whose process has ended. The port and the profile folder stay, so the saves stay too. The new process writes to `restart-<n>/<role>` in the folder of the group |

An ended process stays in the records of the group, and its last output is searched for native errors. A row that kills a process starts that role again before it ends, because the next row needs it.

## Rules for every row

- **End.** A row ends in a run or in the main menu. The reset of the campaign drivers leaves a run from there and knows no other full screen, for example not the Load list.
- **Wait.** Every wait has a limit and a name. No row waits for a guessed time.
- **Judges.** A judge refuses an empty list, a missing record and a missing field. A row that found nothing to judge fails. Expected values come from the content files and from this page.
- **Addresses.** Each row that writes a save of a hosted run gives the unpacked save and the known addresses to `addresses` of [persistence-prohibitions.cjs](../../../src/godot-game/tests/scenarios/persistence-prohibitions.cjs).
- **Paths.** Each row with guests gives every text that a guest shows, with the run folder and the profile folder of the host, to `paths` of the same file.
- **Folders.** Each process has private user data and a private profile folder from `privateFolders`. No row can reach the saves of a real player.
- **Copies.** A row that changes a file of the private game copy puts the old one back at its end, also after an error, because the rows of a group share the copy.

## Rows for one player

The group is `persistence.headless`, the driver [persistence-headless.cjs](../../../src/godot-game/tests/scenarios/persistence-headless.cjs). One solo process runs the rows in this order. Only `exit` starts one guest, for one of its steps. Each case is a file of its own in the folder `persistence` beside the driver.

### 1. `persistence.headless.battle`

Turned on by plan 09-06.

- **Setup:** A fresh profile folder, a solo run. The second part uses the debug setup of the campaign rows that brings zombies to the camp.
- **Actions:** Save after 3 s, leave and load this named save. Then save in the middle of an attack with at least one wounded survivor, one wounded zombie and one corpse, advance 5,000 ms in 50 steps of 100 ms, load that save and advance the same 50 steps without input.
- **Expected:** Host time rises between the press of Save and Saved. The first frame after the load has the same run ID, a time not below the saved one and at most 1,000 ms above it, and the survivor at the saved place with the saved health. After the 50 steps both worlds are equal in time, wave, zombies, survivors, tasks, corpses, buildings, stash, money and outcome.

### 2. `persistence.headless.list`

Turned on by plan 09-06.

- **Setup:** A prepared save folder: three good saves of one run, one cut in the middle, one empty, one with a changed byte, one of compatibility 2 with release 1.0.0, one with an unknown item, a second run of the same name, and a run with a name of 40 Chinese characters.
- **Actions:** Read all rows with keys only. Press Load solo on the save with the unknown item. Delete one save, first Keep and then Delete; a file that is already gone; a file that is held open; a whole run; at last everything. Bring a run to its defeat, press Load save, and go back.
- **Expected:** The newest run and save stand first. Each good row shows its six facts, each bad one its reason, and no bad row can be loaded. The unknown item opens no run, and its ID stands in no frame record. The hashes are unchanged until the first delete. Each delete removes exactly what it names; the held file stays with its reason. The empty list disables Load solo. Each run that an entry of the main menu started leaves one exit save. The defeat writes no save.

### 3. `persistence.headless.saves`

Turned on by plan 09-07.

- **Setup:** The private copy gets `daylightSeconds` 90, `nightSeconds` 30, `openingWaveFreeDays` 8 and `firstScheduledNight` 9, so no attack ends the run. A solo run.
- **Actions:** Save on day 1 and cross the first dawn. Save again, stop this save after half of its bytes, press Save game once more and cross the second dawn before the save goes on. Cross three more dawns and read the folder after each. Then put a file in the place of the folder of the run and cross two dawns: close the run menu after the first failure, press Dismiss with the mouse after the second. Put the folder back, save, leave, and load the dawn save with the highest number.
- **Expected:** The clock goes on by at least 1,000 ms while the save is stopped. The second press shows `save.busy` and writes no file. The manual save is complete first and the dawn save right after it, with the time of the dawn. Each dawn writes exactly one dawn save. After five dawns the three dawn saves with the highest sequences and both manual saves lie in the folder, and nothing else. Saving and then Autosaved stand in the notices. A failed autosave stays in the notices for more than 10 s of steps and 4.5 s of real time, and the line of the run menu has the same text. It goes away with the menu or with Dismiss, and Dismiss is no blow. The saves of before are unchanged, and the next save works. The loaded run has the day of its save and writes no save in the next 1,000 ms.

### 4. `persistence.headless.exit`

Turned on by plan 09-08.

- **Setup:** A hosted run with one manual save. `guest-1` joins for the first way out and quits after it. The fault is a file named `saves` in the place of the save folder. The two defeats use the debug setup `camp` in new runs of one player, because a loaded run takes no arrow of the stand-in.
- **Actions:** Hold a second manual save after half of its bytes, leave, and hold the exit save that waits behind it for at least 1,000 ms. Load the exit save hosted. Leave with the fault: try again, ask to close the window, return to play and walk, leave again, put the folder back and try again. Load that save, and leave once without saving. Load it again, play 2 s and close the window. Start the process again and load the save alone. Let a camp fall while its exit save is held, and close the window on the defeat screen of another one.
- **Expected:** The main menu shows only after the exit save is complete on the disk, and there is one exit save. The guest plays on until the file is there, and then reads that the host ended the session. The failed save names its reason and offers three choices, each of which does its one thing. The run goes on for at least 1,000 ms while the choices show, its port stays open, and a request to close the window changes nothing. Leaving without saving changes no hash. The closed window ends the process with code 0 after one exit save of a later moment, and its page names the role Host. The buttons of the defeat screen wait for the held file, which is from before the defeat. The defeat itself writes no save.

### 5. `persistence.headless.settings`

Turned on by plan 09-11.

- **Setup:** The private copy with the delivered configuration. No run is open.
- **Actions:**
  1. Press New solo run and read all values. Type start night 31, then an empty name. Correct both: start night 4, night waves 10 percent, name "Case camp".
  2. Start and pass nights 1 to 4 with `fixture-step`, the last one until 95 s after nightfall.
  3. Save and leave. Write `daylightSeconds` 300 into `time.json` of the copy.
  4. Open the locked form of the manual save, press arrows, a digit and Tab, and go back. Load that save and leave it. Press New solo run and go back.
  5. Write a text in the place of the day length and press New hosted run. Correct the file to 300, press Start, pass one day and leave.
  6. Hold the UDP port of the host. Press New hosted run, set a name and 5 days between stages, and press Start. Free the port, press Start again, and leave.
  7. Let the camp of a new run with the debug setup `camp` fall. Press New run on the defeat screen and go back.
- **Expected:**
  - The form shows the shipped values with the focus on Start. Start night 31 is named with `time.json`, field, value and reason, and Start is off. The empty name has its reason.
  - Nights 1 to 3 have no regular wave and no zombie of one. Night 4 has one wave at each side with one zombie.
  - The folder has this manual save and one exit save besides the dawn saves. The save has no address of a player.
  - The locked form shows the values of the save, and no key changes one. The loaded run has the day and night that 600 s of daylight give. A new form shows a day of 5 minutes.
  - The wrong file is named with field, value and reason. Its row is empty and off, and five rows show their values. The corrected file opens a run whose first night comes after 300 s.
  - The host without its port stays on the form with the network reason, its name and its values. For 2.5 s this computer hears of no session with that port. After the second Start it hears of one with the name of the run.
  - After the defeat the settings of a new run open with the focus on Start, and Back leads to the main menu.
  - No error of the form shows a path. The file of the copy has its old hash at the end.

### 6. `persistence.headless.killed`

Turned on by plan 09-16. The driver is [killed.cjs](../../../src/godot-game/tests/scenarios/persistence/killed.cjs).

- **Setup:** A profile folder without a run. `preferences.json` beside the profiles has the master volume 40, as all profiles shared it before. The days last 120 s in the private copy, as in the row `saves`.
- **Actions:**
  1. Set the first profile to volume 85 and another key for a jump. Make a second profile, set its volume to 50, and choose the first one again.
  2. Start a run named "First camp", pass one dawn and press Save game once. Note the hashes.
  3. Hold the next save after half of its bytes, `lose` the process and start it again. Read the list. Press Load last save, go back, press Enter, and start.
  4. Hold a save of the loaded run before its move, `lose` the process and start it again. Press Dismiss, quit in the ordinary way and start again.
  5. Start a run and `lose` it before its first save.
  6. Start a run, press Save game, leave it, and start the game again.
  7. Host a run named "Second camp", press Save game, `lose` the process, and load the run from the line. Leave it.
- **Expected:**
  - Both profiles begin with 40. The first one has 85 and its key again after the choice and after each kill.
  - Both earlier files have their hashes after each kill. The list has exactly these two saves of the run, by run ID, number and kind, and never the unfinished one.
  - The line names the run, the day and the number of its newest save, and the mode of the run. Enter and Down with Enter, which name no control, prove that the focus is on New solo run.
  - Back keeps the line, and Enter then opens the locked form again. The loaded run is at most 1,000 ms later than its save, and the line is gone.
  - After Dismiss, after a run without a save and after a run that was left there is no line, no message and no `open-run.json`, also after the next start.
  - The hosted run opens as a hosted one, and this computer hears of its session. Its save has no address, and no text of the menu shows a path.
- **Edge cases:** E-36 is part of this row. A killed process writes no exit save, so the row counts only its own saves.

## Rows for a host and guests

The run group is `persistence.headless.lan`, the driver [persistence-headless-lan.cjs](../../../src/godot-game/tests/scenarios/persistence-headless-lan.cjs). The group of rows is also `persistence.headless`. Four processes with their own profiles share one loopback port, so these rows prove the network path on one computer only.

### 1. `persistence.headless.lan.compatibility`

Turned on by plan 09-12.

- **Setup:** A second copy of the imported game in the run folder, with the hash of `content/animation/bow.json` changed in its content index. A rule table would not do, because the host sends its own rules. An extra player `guest-5` starts from this copy and ends with the row, so no later row meets it. The host and `guest-1` use the normal game.
- **Actions:**
  1. Before a host runs, `guest-5` opens the list and presses Join address with an empty address, with spaces, with a word and with a port that does not exist.
  2. The host starts a run whose name has 40 Chinese characters. `guest-5` chooses its row, then joins by address.
  3. `guest-1` opens the list, chooses the row and presses Join session.
- **Expected:**
  - The empty list says what to do. Each wrong address has its text, the focus goes to the address, and no connection starts.
  - `guest-5` sees the session with the reason for other content, and Join session is off. Its join by address ends with the same reason and host version 9. No record of it has a snapshot, a survivor or a world. The host has one player all the time and notes `admission-rejected:content`.
  - `guest-1` sees run name, host, address, 1 of 4, progress and state. The long name shows whole. The join works.
  - No record and no log line of both has a path of the host.

### 2. `persistence.headless.lan.host`

Turned on by plan 09-12.

- **Setup:** A named hosted run. An extra player `guest-4` has the list open before the host starts. Three guests join one after another.
- **Actions:**
  1. `guest-4` reads the row with one, three and four players, and then joins by address.
  2. `guest-1` goes through its run menu with Down. It sends `save`, `load` and `settings` as actions, each twice. Then it rings the bell of the main building.
  3. The host saves with Save game while each guest holds a key to walk. Then the host leaves.
- **Expected:**
  - The list counts 1 of 4, 3 of 4 and 4 of 4. Only the last one is full, with Join session off. The join by address ends with the reason for a full session.
  - The menu of a guest has Resume, Sound, Controls, Leave and Quit, and no Save. The host refuses all six crafted requests, and the bell rings after them. The hashes of the save folder are the same until the host saves.
  - The save adds one file with the highest sequence. Host time grows on all four computers meanwhile, and each guest walks. The manual save and the exit save pass `addresses`.
  - Each guest reads that the host ended the session. No record and no log line of the four other players has a path of the host.

### 3. `persistence.headless.lan.return`

Turned on by plan 09-13.

- **Setup:** A named hosted run with three guests. Survivor and item IDs of each player are noted. A second game with the profile of `guest-2` starts in the row and ends with it, also after an error.
- **Actions:**
  1. `guest-1` leaves through its run menu, stays away for half a second of host time and joins by address. It does this three times.
  2. The second game joins by address while `guest-2` plays. Then `guest-2` walks.
  3. The host saves with Save game, notes run ID and sequence of the new file and leaves. It selects exactly this save on the Load screen and loads it as a hosted run. All three guests join, `guest-3` first, so the first free survivor is not the right one.
- **Expected:**
  - The first join of each guest says "You now control" with the number of its survivor. The host of the new run has no entry.
  - Each return gives the same survivor, the same item IDs, the entry `Returned` and the sentence "You are back as" with this survivor. The host has records of each absence. In them nobody controls the survivor, and its role is the same before, during and after.
  - Host, `guest-2` and `guest-3` read "{name} left" and then "{name} joined" in each return, and nothing else about a player. `guest-1` reads nothing about itself. The row waits before each return until no such notice stands, because a stack shows three at most.
  - The second game ends with the reason `Connected`, reads it, keeps the focus on Join address and never gets a record of the run. The host counts four players all the time. `guest-2` keeps its survivor and its connection, and it walks.
  - The Load screen begins with the exit save. After the load of the named save all four players, also the host, have the survivors and items they had, and each reads that it is back. The named save and the exit save pass `addresses`.

### 4. `persistence.headless.lan.join`

Turned on by plan 09-14. The notices are from plan 09-24.

- **Setup:** A new run always has six survivors, and four players cannot use them up. So the host saves a new run and leaves. The row takes four survivors with their clothes out of the save and writes it as the next manual save. The game loads and checks it like any other save. The host then walks 22 u to the left, before the first guest joins.
- **Actions:**
  1. `guest-1` joins by address. Then `guest-2` and `guest-3` press Join address in the same moment. The host saves before and after these joins.
  2. `fixture-step` moves the host time over the first dawn. The game writes its autosave.
  3. `guest-1` leaves.
  4. The host leaves and loads the newest save of the kind `dawn` as a hosted run. The list starts with the exit save. `guest-2` joins, then `guest-3`.
- **Expected:**
  - `guest-1` has the entry `Assigned`, the only free survivor and its sentence. The other two have the entry `Waiting` and read "No free survivor. You are spectating.". They spectate without a possible Respawn, and their camera is at the main building.
  - Both saves have the same number of living survivors and of each item. The host time grows during each join.
  - The autosave is whole, has the new day and both waiting players, and passes `addresses`.
  - The waiting player with the lower number controls the survivor of `guest-1` and reads "You now control". The other one still waits.
  - After the load one guest has a survivor and the other one waits.
  - Until `guest-1` leaves, the host reads "{name} joined" for each guest and then "{name} left". Each guest reads exactly what the host read after this guest came in, and nothing about itself.
  - All peers agree on the public world and the known ground three times: with two watchers, after the handover and after the load. No record of a guest has a hidden fact.

### 5. `persistence.headless.lan.loss`

Turned on by plan 09-15.

- **Setup:** The host starts from its own copy of the game, in which the club in `combat.json` does 40 damage and not 18. `guest-2` plays a run of its own first and leaves it. Then the host opens a named run, `guest-1` and `guest-2` join, and `fixture-step` moves the host over the first dawn. The row notes the dawn save, the hashes of all saves, and survivor and item IDs of both guests.
- **Actions:**
  1. `lose` kills `guest-2` while everybody plays. After the notices `again` starts it on its own profile folder, and it joins.
  2. The newest record of both guests is noted. `lose` kills the host. When both guests are in the main menu, `guest-1` plays a run of its own and leaves it.
  3. `again` starts the host. It selects exactly the dawn save and loads it as a hosted run. `guest-2` joins first, then `guest-1`.
  4. The host leaves through its run menu.
- **Expected:**
  - The club shows "Damage 40" on all three players after the first join, after the return of `guest-2` and after the load. It shows "Damage 18" in the own runs of both guests, before and after they followed the host.
  - The host and `guest-1` read "{name} lost connection" in exactly one unbroken stretch, at the loss limit after the kill, and never "{name} left". They read "{name} joined" once. `guest-2` has the survivor and the items it had.
  - In the noted record both guests play. They first read that the host does not answer, with their world still on the screen. The data of the run goes when the connection breaks, about 5 s after the kill, and the last picture stays (U-85). At the loss limit after the last message, and not before it, the reason is `HostLost` and the main menu says "The connection to the host was lost." Reason and text each stand in exactly one unbroken stretch, also after `guest-1` came back from its own run. The time counts on the clock of each player.
  - A killed host writes no exit save. The dawn save is the newest one, and all saves have the hashes from before. The loaded run is not older than the save. Both guests have the survivor and the items they had.
  - When the host leaves, both guests read "The host ended the session." once in the main menu, at once and without a notice about silence.
  - The dawn save passes `addresses`, and all records and logs of the guests pass `paths`.
- **Edge cases:** E-37 is part of this row. E-38, the loss of a host while a guest still joins, is not. The steps of a join last a few frames, so a kill from outside could not say in which one it came. `Phase09_E038_HostLostWhileJoining_GivesHostLoss` proves it for each step.

## Rows in a window

Every key and every click in these rows is a physical one in the owned window. [persistence-window.cjs](../../../src/godot-game/tests/scenarios/persistence-window.cjs) has the names of the controls and the judges, [persistence-steps.cjs](../../../src/godot-game/tests/scenarios/persistence-steps.cjs) the steps of a player, and [persistence-surfaces.cjs](../../../src/godot-game/tests/scenarios/persistence-surfaces.cjs) the table of all screens. Each judge has a sample in `persistence-window.test.cjs` that it must refuse. A picture is taken only of a draw that its judge accepts, and a picture also needs a look by eye.

The rows run in the order `persistence.solo`, `persistence.solo.expanded`, `persistence.solo.large`, `persistence.lan`. The two walks have a run group of their own, because the game reads its texts and its size only at its start.

### 1. `persistence.solo.screens`

- **Setup:** one player with a new profile in the main menu.
- **Actions:**
  1. The profile gets a name of 40 Chinese characters. The settings of the main menu with Sound, Picture and Controls open with the keys and then with the mouse.
  2. The settings of a solo run are filled with the keyboard. The name has Cyrillic and Chinese letters. Stage days go up and down with the keys and the buttons, the day gets 29.5 minutes, and the field of the night stays empty for a moment. Reset brings the values back.
  3. The run is saved. A second save fails, because its folder is taken away, and one click on Dismiss takes its notice away. The player leaves while the exit save is held.
  4. The Load screen shows the own saves and three prepared ones: damaged, foreign, and one of a run with a name of 40 characters. The question before Delete is refused with Escape and with Keep, then accepted once.
  5. The newest save is loaded with its locked settings. Leaving fails once, the player returns to play and leaves again.
- **Expected:** the judges `whole`, `threeLooks`, `sixFacts`, `controlsShown` and `escapeStep` pass. An empty field locks Start. Reset leaves the name. The runs are left, the saves right, the newest first. A save that cannot be loaded says why and locks both buttons. Keep changes no file, and Delete takes exactly one away.
- **In the evidence:** the rectangles of the focus, the main button and the selected row of each start screen (`looks`).

### 2. `persistence.solo.play-on`

- **Setup:** the fixture `camp-last-portal`. The others are at the fire, and the survivor stands in the range of the stand-in.
- **Actions:** the inventory, the camp window, the map, the in-run menu, Sound, Controls, a held save and the victory card open one after the other. Behind each of them the clock goes on for two seconds, an arrow hits, and the player clicks on a free place and presses Escape. Then the survivor stands beside two targets, and E, Escape, E and a click choose one.
- **Expected:** the judges `clockWent`, `clickedOnly`, `escapeStep` and `selectorRows` pass. The red edge shows behind each surface. The list of targets opens no panel and leaves the survivor visible.

### 3. `persistence.solo.surfaces`

- **Setup:** a copy of the game with the longer texts of `expanded.json`.
- **Actions:** the walk opens each of the 37 views of the table, takes its picture and closes it. The table has all 14 surfaces of section 13.1 of the specification, by their names.
- **Expected:** each view passes `whole`. Its texts are the ones that the game reads (`says`), and each named button is free. The game counts in 1280x720 and the menu stands at its place (`sameUnits`). Only the panels of the camp and the bags, the HUD, the step buttons of the settings and the title of the list of targets may end a long text with an ellipsis (U-129, U-168, U-176). The in-run menu has two views, because the long texts make its list scroll.

### 4. `persistence.solo.surfaces-large`

The same walk with the same checks in pictures of 1920x1080. This row runs at 1920x1080. It is an exception from the rule of `docs/workflow/local-testing.md` that every routine local window is 1280x720, because the interface contract asks for both sizes. The decision stands in `09-DECISIONS.md`. The window is alone on the desktop, and the desktop must have room for it.

### 5. `persistence.lan.join`

- **Setup:** the guest has a name with Latin, Cyrillic and Chinese letters. The host opens a run through its settings, with a name of 40 Chinese characters. A host with other game content runs beside it without a window.
- **Actions:**
  1. The guest opens the LAN list, selects the run with other content and then the one of the host.
  2. The host without a window ends. The guest joins a run that never answers and presses Cancel. On one computer a real join takes about 0.4 s, which is too short for a click. So the driver repeats what the host tells the network, with the port of a place that is silent (U-131).
  3. The guest joins the run of the host from the list.
  4. Both open the in-run menu, and the guest opens its map.
- **Expected:** the other run shows its reason, and Join session is off. The row of the host has its name, the host, an address and "1/4 players". The loading screen names the run and offers Cancel, and its steps come in order (`joinShown`). The guest reads "You now control" with its survivor, and the host reads that the guest joined. The host sees the whole name over the guest (`labelled`). Both maps show the same ground, and no portal. The menu of the host has seven entries, the whole name of the run and an address, and the one of the guest has no address (`addressLine`).

### 6. `persistence.lan.return`

- **Setup:** the fixture `camp-last-portal` with one guest.
- **Actions:** the guest leaves with the in-run menu and joins again. The host saves. The stand-in kills the survivor of the guest with its club, the guest leaves without Respawn and joins again. The next survivor dies too, and the guest clicks Respawn.
- **Expected:** first the same survivor and "You are back as", then another survivor and "Your old survivor is dead", then a third one. Each sentence and the card of the spectator show whole. The save of the host passes `addresses` (N-01).

### 7. `persistence.lan.loss`

- **Setup:** the fixture `camp` with one guest in a window and one without. Two windows are enough for three players.
- **Actions:**
  1. The host turns its master volume to 0, opens the inventory and is hit by an arrow. The guest does the same.
  2. Both inventories stay open. `fixture-step` moves the host time to 25 s before dusk.
  3. A portal that nobody found is destroyed. Three seconds pass.
  4. `lose` kills the guest without a window, and after the notices the host.
- **Expected:** `warned` passes for the hit, for the clock and for the lost guest, on both windows. `stillQuiet` finds no new text after the portal (U-03). The guest first reads that the host does not answer, then stands in the main menu without a panel and with one message (`hostLost`).
- It is the last row of its group, because the host is gone. `terminal.cjs` accepts the two kills only for this case and never in a production record.

In all three rows every drawn text of each guest passes `paths` with the folder of the run and the folder of the profile of the host (N-02). The evidence has the number of searched draws, which must be above 0.

`persistence.lan.join.four-player`, `persistence.lan.return.four-player` and `persistence.lan.loss.four-player` are planned for owner 11 (U-11, U-22 of Phase 8). They use the same bodies with three guests. In the last one the killed guest has a window, because a run for four has no free place.

### From rendered check to row

The numbers are the rendered checks of the [interface contract](09-UI-SPEC.md). "Picture 7" is point 7 of the pictures in [plan 09-22](09-22-PLAN.md), task 4, which has each point at both sizes and with both catalogs. The rows `screens`, `play-on` and those on the LAN run only at 1280x720, so the large size of their checks is seen in these pictures alone.

| Check | Shown by a row (IDs after `persistence.`) | Shown only by a picture of 09-22 or a test |
| --- | --- | --- |
| 1 | `solo.screens`: name of 40 characters, menu without the recovery line | Picture 1: the recovery line |
| 2 | `solo.screens`: new solo, changed rows, 29.5 minutes, an empty field. Both `surfaces` rows: hosted with a wrong value, locked | Picture 2: 30 minutes and each other kind of error; `SetupModelTests` for the four parts of each error |
| 3 | Both `surfaces` rows: the filled Load screen | |
| 4 | `solo.screens`: several runs, a run name of 40 characters, damaged, incompatible, the question for a save. Both `surfaces` rows: empty | Picture 4: exactly one run, and the question for a whole run |
| 5 | Both `surfaces` rows: all entries. `lan.join`: name and address of the host. `solo.play-on`: the Controls page | Picture 5: the save line with a failure, and the clock above the cover |
| 6 | `solo.screens`: the pages Saving and ExitFailed. Both `surfaces` rows: the question before leaving, ExitFailed | Picture 6: the question before Quit |
| 7 | `solo.screens`: solo play. `lan.loss`: over the inventory | Picture 7: four players, camp window, site panel, map, run menu, the drag to the drop field, and a failed save, a lost connection and the alarm sign at once; `NoticeLedgerTests` for all places as numbers |
| 8 | `lan.join`: LAN row and loading screen with 40 characters, the refusal for content, `entry.control`. `lan.return`: `entry.back`, `entry.control-dead` | Picture 8: each other refusal in the feedback line, `entry.control-taken`, `entry.spectate` and the waiting card; `SessionReturnTests` and `LateJoinTests` for the rules behind them |
| 9 | `solo.play-on` and both `surfaces` rows: two rows, the survivor is visible | Picture 9: seven rows, beside the rally prompt, over the victory card, both ends of the world; `TargetChoiceTests` with `SevenTargets_Scroll` and `Place_AtBothEndsOfTheWorld_KeepsTheSurvivorVisible` |
| 10 | Both `surfaces` rows | |
| 11 | `solo.screens` stores the three rectangles | Picture 11: whether the three looks differ |
| 12 | `lan.join`: one label with three scripts | Picture 12: four players close together, one with a name of 40 characters; `SessionNoticeTests` for the levels and the width |
| 13 | Both `surfaces` rows | |
| UI 25 | `lan.loss`: over the inventory | Picture 7: over each other panel; `NoticeLedgerTests` |
| UI 26 | Both `surfaces` rows | |
| UI 42 | Both `surfaces` rows | |
| UI 44 | `lan.loss` | |

## Times

The plan that turns a row on writes its measured seconds here. The allowance of a row is 1.4 times its slowest measured pass, rounded up to 10 s, and at least 60 s. The solo group adds 60 s for the start and 20 s for each reset, the group with guests 120 s and 40 s.

| Row | Measured passes in s | Allowance in s |
| --- | --- | --- |
| battle | 61.5, 62.9, 65.4 | 100 |
| list | 36.3, 33.1, 32.1 | 60 |
| saves | 31.9, 29.7, 32.1 | 60 |
| exit | 41.2, 38.5, 38.7 | 60 |
| settings | 31.2, 31.1, 31.0 | 60 |
| killed | 35.7, 36.8, 36.0; in the group 37.4 | 60 |
| lan.compatibility | 8.9, 8.8, 9.4, 10.4; on a busy disk 22.0, 51.4 | 80 |
| lan.host | 35.0, 16.0, 21.7, 17.6 | 60 |
| lan.return | 22.1, 21.6, 11.4, 21.4; with the notices of 09-24 52.8, 33.8 | 80 |
| lan.join | 23.0, 27.0, 22.8, 44.8, 42.6, 38.8, 33.5; with the notices 17.9, 31.8 | 70 |
| lan.loss | 50.5, 49.8, 49.8 | 80 |

### Rows in a window

These limits are the start values of the plan. Runs without a window and with injected input needed the times in the third column. They are no evidence. All seven rows have passed in a window since, see [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md). The slowest one with a report of its own needed 105.3 s with the start and the end of its group. So each limit is more than 1.4 times the slowest pass, and none of them changed.

| Row | Allowance in s | Dry run in s |
| --- | --- | --- |
| solo.screens | 360 | 15 |
| solo.play-on | 360 | 44 |
| solo.surfaces | 600 | 71 |
| solo.surfaces-large | 600 | 72 |
| lan.join | 360, with four players 480 | 17 |
| lan.return | 360, with four players 480 | 11 |
| lan.loss | 360, with four players 480 | 47 |

A solo group adds 120 s for the start and 20 s for each row, a LAN group 180 s and 30 s.
