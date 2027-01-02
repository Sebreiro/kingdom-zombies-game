# Phase 9 decisions made without the creator

Run: `/gsd-autonomous --only 9`, started 2026-12-29. Rule: docs/workflow/unattended-decisions.md

## U-01: Use the existing specification and context
- **Step:** discuss
- **Kind:** scope
- **Question or problem:** The creator settled `09-SPEC.md` and `09-CONTEXT.md` (D-01 to D-16) on 2026-12-28, before this run started. The run would otherwise discuss the phase again.
- **Options:** use both documents as they are; discuss the phase again
- **Chosen:** Use both. They are one day old and match `dev` at `1b3b3f0e`. Where D-01 and D-05 narrow a sentence of the specification, the context is the creator's later word, and the edits of the specification are part of the phase.
- **Follow-up:** none

## U-02: No AI design contract
- **Step:** plan
- **Kind:** scope
- **Question or problem:** The planning step offers a design contract for phases that build an AI system. The hook is active for every phase.
- **Options:** run it; skip it
- **Chosen:** Skip it. The phase builds saves, sessions and screens and contains no AI model or AI service.
- **Follow-up:** none

## U-03: Retaliation still gets no warning
- **Step:** plan (UI contract)
- **Kind:** scope
- **Question or problem:** R25, its acceptance line and E-53 of `09-SPEC.md` (2026-12-28) name four warnings, retaliation among them. Section 17.7 of the 0.1 specification (creator decision of 2026-12-22), scenario A-46 and a rule of Phase 8 with its own test say that retaliation has no warning.
- **Options:** show a retaliation notice; keep retaliation silent and prove three warnings
- **Chosen:** Keep it silent. R25 repeats an old sentence of section 13.1 that 17.7 had already replaced, and neither interview of 2026-12-28 asked about it. The three warnings are damage, approaching night and disconnection. R25, the acceptance line, E-53 and the old sentence of 13.1 are corrected with the document work of R27. If the creator wants the warning after all, it is one more notice.
- **Follow-up:** creator review at phase end

## U-04: Ranges of the values on the run settings screen
- **Step:** plan (UI contract and research)
- **Kind:** design
- **Question or problem:** The context leaves the ranges of the two wave percentages open. The file check allows a day of at most 10 minutes, which is also the shipped value, so the host could only make the day shorter. A night below 90 seconds drops zombies that were not released yet.
- **Options:** percentages 10 to 200 % or 25 to 300 %; day up to 10 minutes, or a limit of its own up to 30 minutes; night from 1.5 or from 2 minutes
- **Chosen:** Percentages 10 to 200 % in steps of 10, typed values may be any whole percent, rounded to the nearest whole number and never below 1. With 200 % the largest night stays inside the tested world of 300 zombies. Day 1 to 30 minutes and night 2 to 30 minutes in half-minute steps. The two phase lengths get a limit of their own (1800 s); the general limit of 600 s for other durations stays. Start night and days between stages 1 to 30. The ranges are documented fields of `session-save.json`, so a change needs no code. A valid file value outside the screen range is accepted while the host does not touch it.
- **Follow-up:** one existing test pins 600.001 s as refused for a phase; it changes on purpose in the same plan

## U-05: When the recovery line goes away
- **Step:** plan (UI contract)
- **Kind:** design
- **Question or problem:** D-16 leaves open how long the line about a run that did not end normally stays.
- **Options:** after loading the run once; after dismissing it; both
- **Chosen:** It goes away after its run is started, after Dismiss, or after another run is started. It loads the run in the mode it had, solo or hosted.
- **Follow-up:** none

## U-06: What happens to configuration fields that nothing reads
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** A name scan finds about 230 to 260 field paths in the 16 loaded files, and nearly all of `session-save.json`, `presentation.json` and `local-preferences.json`, that no code reads. R11 asks that every shipped field is read or removed.
- **Options:** remove them; check them against one fixed value; read all of them
- **Chosen:** Sort them by one rule. A value that the 0.1 specification calls configurable is read and used. A field that describes a rule in words, or that could only ever hold one value, is removed, because it is no setting and a check against a fixed value would only pretend that it is one. Display and scale fields go, because there are no display settings. The list with the choice per field is part of the plan that edits the tables. A test then proves that a change of every remaining field has an effect or an error.
- **Follow-up:** none

## U-07: Test runs after a repair
- **Step:** plan (research)
- **Kind:** verification
- **Question or problem:** Step 8 of `docs/workflow/local-testing.md` reruns the whole selected set after repairs, about four hours each time. The creator said on 2026-12-26, at the end of Phase 8, to rerun only failed tests after a repair.
- **Options:** the whole set again; only the failed and the affected cases
- **Chosen:** The creator's later instruction. One full pass at the end of the phase; after a repair only the failed cases and those that check the repaired place. The evidence names the commit of each pass.
- **Follow-up:** none

## U-08: Names with characters that the font does not have
- **Step:** plan (research)
- **Kind:** bug
- **Question or problem:** Issue 51: a player name with Chinese characters or emoji shows boxes in the HUD. E-10, E-15, E-30 and E-52 of this phase need such names to be readable in the new lists.
- **Options:** repair it in this phase; leave it open and accept boxes
- **Chosen:** Repair it in this phase, because its acceptance criteria cannot be met without it.
- **Follow-up:** closes issue 51 when it is proven

## U-09: How the text rule is checked
- **Step:** plan (research)
- **Kind:** verification
- **Question or problem:** R24 needs a test that finds player-facing text outside the catalog. About 215 texts in code and 24 in scenes are outside it today.
- **Options:** a new compiler analyzer; a scan script with its own test
- **Chosen:** A scan script in the existing tools. A new analyzer would start the 80-minute rule group on each change and gives no better proof here.
- **Follow-up:** none

## U-10: A player who joins when no survivor is free
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** R13 says that such a player spectates. It does not say how the player gets a survivor later. Today the way back into the game is the Respawn button after a death, and this player never died.
- **Options:** wait for a button; join the waiting queue at once
- **Chosen:** The queue at once, by the rule that a death already uses: the next free survivor goes to the first in the queue. The spectator card shows "waiting" instead of "Respawn".
- **Follow-up:** none

## U-11: What must be equal between host and guest
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** R17 needs a protocol, a release and a content identity. The game has no release number anywhere. The host now sends the rules of its run to each guest, so the rule files of a guest may differ.
- **Options:** where the release number lives; whether the rule files count as content
- **Chosen:** The release is `config/version` in `project.godot`, "0.1.0", and saves record the same number. The content identity is one hash over the content packs without the rule files, because the host sends those. The protocol number rises once in this phase, and the first part of the greeting keeps a fixed form, so a refused guest can always read which part differs. The mark that decides whether a save can be loaded (D-06) is separate from the release and keeps one value.
- **Follow-up:** none

## U-12: Who a returning player is
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** A guest is known by its profile ID. On the LAN another player could send the same ID. A player who comes back within ten seconds of a crash still counts as connected.
- **Options:** passwords or keys; trust the LAN. Wait for the time limit; replace a silent connection
- **Chosen:** Trust the LAN, as version 0.1 has no accounts, and say so in the documentation. A survivor that somebody controls is never handed over. A connection that has been silent for more than two seconds is replaced by the returning player; before that the player reads a clear text.
- **Follow-up:** none

## U-13: A save that is loaded under another profile
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** Saves belong to the computer, and the host may choose another profile before loading.
- **Options:** always the survivor of the host in the save; the survivor linked to the loading profile
- **Chosen:** The survivor linked to the loading profile when it is alive and free, otherwise the one the host had in the save.
- **Follow-up:** none

## U-14: Sound and key settings are stored per computer today
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** R23 of `09-SPEC.md` says that both are already stored per profile. The code stores them once per computer, so E-50 and the acceptance of R23 fail today.
- **Options:** change the storage; change the requirement
- **Chosen:** Change the storage. Each profile gets its own settings. The settings a player has now are copied to each profile when it first needs them, so nobody loses key bindings.
- **Follow-up:** none

## U-15: Defeat, window close and exit save together
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The camp can fall while the exit save is being written, and a player can close the window again while the three choices are shown.
- **Options:** stop the save; let it finish. Treat the second close as "leave without saving"; ignore it
- **Chosen:** A save that has started finishes; it holds a moment before the defeat and is a normal exit save. A second close request keeps the three choices open and never counts as an answer. A guest who closes the window sends a goodbye first, so the others read "left" and not "lost connection".
- **Follow-up:** none

## U-16: Recommendations of the research
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The combined research leaves 24 smaller questions with a recommended answer each (Rec-1 to Rec-24).
- **Options:** as listed there
- **Chosen:** All 24 as recommended, in [09-RESEARCH.md](09-RESEARCH.md#open-questions-resolved). Those a player or designer notices most: `presentation.json` stays, cut to values that the game reads; a save made by a newer save format is listed and refused, never guessed; names in other scripts use the fonts of the computer, so a computer without such a font still shows boxes.
- **Follow-up:** none

## U-17: The open pull request for ground textures
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** Draft pull request 62 changes the specification, the field documentation, the content packs and some screens that this phase also changes. Only the creator can merge it.
- **Options:** wait for it; go on and merge `dev` when it lands
- **Chosen:** Go on. Fetch `origin/dev` before each plan and merge it as soon as something lands there. Plans that change the specification or the packs check this first. The number of the amendment is the next free one when it is written.
- **Follow-up:** if it lands after the full test pass, repeat the affected cases

## U-18: The outline of the plans
- **Step:** plan (outline)
- **Kind:** scope
- **Question or problem:** The plans are written at the same time by several agents. What two plans share must be fixed before. Three plans of the research held two kinds of work each.
- **Options:** 23 plans as in the research; split the three
- **Chosen:** 26 plans, as [09-PLAN-OUTLINE.md](09-PLAN-OUTLINE.md) says. Its ten decisions in section 11 are taken over. Those with an effect outside the code:
  - The autosave at dawn can be turned off by an empty list of triggers in `session-save.json`. The save on exit has no switch.
  - Allowed values in `session-save.json`: time until a connection counts as lost 3 to 60 s, time to join 5 to 120 s, kept autosaves 1 to 100.
  - A broken `session-save.json` on a computer that wants to join is told on the LAN screen, and no join starts.
  - The run ID is the identity of a run. Two runs may have the same name and never mix.
- **Follow-up:** none

## U-19: A quick return after a lost connection
- **Step:** plan (09-13, 09-14)
- **Kind:** design
- **Question or problem:** A player whose connection is silent comes back while another player waits for a free survivor. Who gets the survivor?
- **Options:** the waiting player, by the rule of the queue; the owner
- **Chosen:** The owner. The survivor moves from the old connection to the new one in one step, so the queue cannot take it. After a goodbye or after the time limit the queue comes first, as U-10 says. A full session still shows "Full" and cannot be joined from the list (R12), so in a full session a quick return needs the manual address.
- **Follow-up:** none

## U-20: Smaller choices of the plan authors
- **Step:** plan
- **Kind:** design
- **Question or problem:** While the 26 plans were written, small questions came up that the documents did not answer.
- **Options:** as named in the plans
- **Chosen:** Those a player or a designer can notice:
  - The autosave rule counts damaged autosaves too.
  - Quit waits for a save that is still being written.
  - The host sees at most two addresses of the computer in the run menu.
  - A host who was dead when the run was saved waits for a survivor after the load.
  - Health and stamina are shown as whole numbers, and a living survivor shows at least 1.
  - The list of the target selector has no number keys.
  - A field that is checked against one fixed value today stays, because a change of it gives an error. U-06 removes only fields that nothing reads. About 760 fields get a real purpose in the documentation in place of a generated sentence.
  - A field in a configuration file that the game does not know is ignored and not refused, so that later versions can add fields.
  - The rows of the inspection hub are judged by what a program can measure, never by ear.
- **Follow-up:** issue 53 stays open with its fourth point, the transparent deer, which is a picture file and not part of this phase

## U-21: One test window in full size
- **Step:** plan (09-21)
- **Kind:** test
- **Question or problem:** The rule for local tests says that each game window has 1280x720. R22 asks that the screens also work at 1920x1080.
- **Options:** pictures only; one test row with a large window; all rows in both sizes
- **Chosen:** One row, `persistence.solo.surfaces-large`, uses 1920x1080, alone on the desktop and in its own group. All other rows keep 1280x720. The scenario page names the exception.
- **Follow-up:** none

## U-22: What the check of the plans changed
- **Step:** plan (check, round 1)
- **Kind:** design
- **Question or problem:** Five independent checks found six blockers and about 30 weaker points in the 26 plans.
- **Options:** as named in the plans
- **Chosen:** Those a player or a later developer can notice:
  - A new save is read back from the disk before older saves may be deleted. If the read refuses it, the save counts as failed and nothing is deleted.
  - Each stored list of values has fixed numbers, guarded by a test. New values go at the end. A newer .NET runtime needs a conversion step for older saves. Both are in the written rules for later releases (D-06).
  - The notice about a silent host starts after 2 seconds without a message, or when the connection is gone. The guest leaves only at the limit of the session file.
  - A run that begins while the last session is still closing gets its own exit save.
  - When the exit save is done, a waiting dawn save of the same run is dropped, because the exit save is newer.
  - `ranges.siteUnits` and `ranges.rallyUnits` are removed, because other files already hold these distances.
  - After a failed load the focus is on the list of saves.
- **Follow-up:** none

## U-23: How an error carries file, field, value and reason
- **Step:** plan (check, round 2)
- **Kind:** architecture
- **Question or problem:** The plans let `DefinitionFault` and `SaveFault` derive from `System.IO.InvalidDataException`. That class is sealed in .NET, so the code would not compile. About 50 test files and many readers rely on `InvalidDataException`.
- **Options:** a new base class with changes in all readers and tests; a plain value inside the present exception
- **Chosen:** A plain value. The readers throw `InvalidDataException` with the present message, and `DefinitionFault` travels as part of its inner exception. No present catch and no present test changes. `SaveFault` is new and has no old users, so it derives from `Exception`.
- **Follow-up:** none

## U-24: The name of the save error
- **Step:** plan (check, round 2)
- **Kind:** architecture
- **Question or problem:** `SaveFault` is a public exception, and the code rules demand that such a name ends with `Exception` (CA1710).
- **Options:** suppress the rule at the class; rename the class
- **Chosen:** The class is called `SaveException`. U-22 and U-23 mean this class where they say `SaveFault`.
- **Follow-up:** none

## U-25: Time limit of an older test row
- **Step:** plan (09-17)
- **Kind:** test
- **Question or problem:** The target selector adds steps to the row `campaign.headless.assault` of Phase 8. It needed 106.2 s of its 150 s, and the rule of the project asks for 1.4 times the measured time.
- **Options:** leave the limit and risk a red row for a correct game; raise it by the rule when the measured time needs it
- **Chosen:** Plan 09-17 may raise this one limit by the 1.4 rule, with both measured times in its summary. No check and no expected value of the row changes.
- **Follow-up:** none

## U-26: Time limit of the row for the camp walls
- **Step:** plan (check, round 3)
- **Kind:** test
- **Question or problem:** U-25 names one row, but plan 09-17 also adds steps to `camp.headless.walls` (limit 60 s): both sites stand in the list, and each row must open its own site.
- **Options:** keep 60 s and ask again when it does not fit; the rule of U-25 for this row too
- **Chosen:** The rule of U-25 holds for `camp.headless.walls` too: only when the measured time needs it, only to what the 1.4 rule gives, both times in the summary, no check changed.
- **Follow-up:** none


## U-27: Small points of the save file that its form left open
- **Step:** execute 09-04
- **Kind:** design
- **Question or problem:** The form of the file stays readable for all later releases (D-06). The plan does not say what a list shows of a field outside its limits, what a reader does with a field it does not know, and what a version number is that does not fit into 32 bits.
- **Options:** refuse as early as possible; stay open for what a later release may add
- **Chosen:** What a later release can still extend:
  - A field that the reader does not know is left alone, in every format. So a later release can add a field without a new format when older games may ignore it.
  - A field outside its limits is shown empty, like one that cannot be read. So a crafted name of many thousand letters never reaches a screen.
  - `format` and `compatibility` are plain whole numbers from 1 to 2,147,483,647. Any other text counts as damaged and not as a newer game.
- **Follow-up:** none

## U-28: Small points of the save folder that its rules left open
- **Step:** execute 09-04
- **Kind:** design
- **Question or problem:** The rules of the folder do not say whether a folder or a link with the exact name of a save takes its number, what a deletion says to a save that is not one of the game, and which name a run gets when its newest file was copied from another run.
- **Options:** look only at good files; count and protect everything that has such a name
- **Chosen:** Nothing is ever replaced and nothing foreign is touched:
  - A folder or a link with the exact name of a save takes its number, although the list does not show it. Else each next save would fail at the same name.
  - A deletion or a load of an entry outside the exact form, or behind a link, is refused with `Delete` or `Read`.
  - A file that was copied from another run never gives its name to the run where it lies now.
- **Follow-up:** none

## U-29: The usual port in the address line of the host
- **Step:** execute 09-05
- **Kind:** design
- **Question or problem:** The plan shows the port behind an address when it is not 24680. The game never hosts on 24680. A host listens on 47778, and the join field takes 47778 for an address without a port. With the number of the plan each ordinary host would show `:47778`.
- **Options:** follow the number of the plan; compare with the port that the join field uses
- **Chosen:** The port shows only when it is not 47778. The number has one home now, `FoundationEndpoint.DefaultPort`, for the host, the join field and this line.
- **Follow-up:** none

## U-30: Answers of saves that never get a file of their own
- **Step:** execute 09-05
- **Kind:** design
- **Question or problem:** The plan says that a save that waits gets its answer once, but not what a waiting dawn save hears when a newer dawn or a finished exit save takes its place, and not which save comes first when an exit save is asked again inside the answer of a failed one.
- **Options:** no answer; the answer null as for a run that ended first
- **Chosen:** The replaced save gets null, because no file was made for it. After a failed exit save a waiting dawn save always goes first, also when the exit save is asked again at once.
- **Follow-up:** none

## U-31: What the Load screen shows when a fact is missing
- **Step:** execute 09-06
- **Kind:** design
- **Question or problem:** The page of the screens does not say what a row shows when its file gives no facts, or what the screen does when only a part of the folder can be read.
- **Options:** leave the fact out; guess it from the file name; say that it is unknown
- **Chosen:** Nothing is guessed that the file does not prove:
  - A save without facts is called "Damaged save", has the time of its file, the name of its run and "Result unknown". A run without any name is "Unknown run".
  - When some runs can be read and others not, the rows show and the reason stands in the reason area. When no run can be read, the reason stands in the middle, only Back works and has the focus.
  - A file that is gone at the moment of a load or a delete only leaves the list. The next row takes the selection.
  - A save that turns out to need another release while it loads shows the text of unknown content.
- **Follow-up:** none

## U-32: The focus in the main menu
- **Step:** execute 09-06
- **Kind:** design
- **Question or problem:** The six entries stand in two columns. The plan does not say where Up from the first row leads, or which entry has the focus after a start that failed.
- **Options:** stop at the edge; go round in the column
- **Chosen:** The arrows go round in their column and their row. The focus comes back to the entry that opened a screen. After a run, also after a start that failed, it is on New solo run. Messages that named buttons of the old menu have new texts without those names.
- **Follow-up:** none

## U-33: A clock that stands for the saved battle
- **Step:** execute 09-06
- **Kind:** design
- **Question or problem:** The row `battle` compares two runs after the same 50 steps. The time of the frames also moves the world between the steps, and it is never the same twice, so the two runs could not be equal.
- **Options:** compare with a tolerance; compare only a few facts; let a test stop the time of the frames
- **Chosen:** A debug build takes the driver request `fixture-hold`. While it holds, a frame gives the run 0 ms and only `fixture-step` moves the world. It works only in a process that a test owns, and a release build does not have it. So the row compares the whole saved run without a tolerance. Only the session, the revision number, the number of the next command, and the name and the actor of the player may differ.
- **Follow-up:** none

## U-34: The hour of a summer save in winter
- **Step:** execute 09-06
- **Kind:** bug
- **Question or problem:** The row `list` found that each save showed its time with the clock shift of today. A save from September showed one hour too early in December. The build forbids `DateTime` by name, so that no game code reads a clock of its own, and the engine knows only the shift of today.
- **Options:** leave the wrong hour; write the shift into each save; ask the time zone of the computer for the shift at the saved second
- **Chosen:** `LocalClock.Shift` asks the time zone for the shift at the saved second. It gets the second as a number and reads no clock, so the reason of the rule holds. No rule was suppressed. The value for the time zone passes through `DateOnly.ToDateTime`, which the check does not report. Whoever reviews this can still prefer another way.
- **Follow-up:** none

## U-35: Which notice waits in a row that is too small
- **Step:** execute 09-07
- **Kind:** design
- **Question or problem:** The UI specification says what fits into the lower band and on the map for lost connections and a failed save. It does not say what a less important notice does when a more important one has no room, or what a failed save does with the "Saving…" that must stay for 500 ms.
- **Options:** nothing passes a notice that waits; a smaller notice may use the free room
- **Chosen:** Each notice takes room by its importance, and a smaller one may use what a waiting one leaves free. Only lost connections keep their order: no later one passes an earlier one, so they take turns. The room that is left goes in equal parts to the names that are cut. A failed save takes the place of its "Saving…" at once, because a failure must not wait. A good save waits until the 500 ms are over.
- **Follow-up:** none

## U-36: When the run menu takes a failed save away
- **Step:** execute 09-07
- **Kind:** design
- **Question or problem:** A failed save goes away when the run menu closes after its line showed it. The victory card opens the same menu on the question about leaving, where that line does not stand.
- **Options:** every closed menu counts; only a menu whose main page was shown counts
- **Chosen:** Only the main page counts. A player who answers Stay to the question of the victory card still sees the failure. After Dismiss the line of an open menu is empty too, so the line and the notice never tell different things.
- **Follow-up:** none

## U-37: How a camp falls in the row exit
- **Step:** execute 09-08
- **Kind:** design
- **Question or problem:** The plan wants a loaded run to come to its defeat in the way of the row `list`. That way shoots the main building with a stand-in, and only a run that a fixture started takes such a hit. A loaded run is no such run.
- **Options:** let a loaded run take the hits of a test too; wait until a natural attack takes the camp; take new runs with the setup `camp`
- **Chosen:** The row loads the save of the closed window alone and leaves it. Then two new runs with the setup `camp` fall, one while its exit save is held and one before the window closes. The way out and the save do not know how a run began, so the proof is the same. The setups for tests get no new right.
- **Follow-up:** none

## U-38: The place of the target selector over the lower ground line
- **Step:** execute (merge of pull request 62)
- **Kind:** design
- **Question or problem:** Pull request 62 put the ground line 84 px lower on the screen, at y 624, and the rally prompt into the sky, at y 140 to 260. The selector of plan 09-17 was to end at y 512 and to begin at about y 224 with five rows. So it would cover a part of the prompt and stand far above the ground.
- **Options:** keep y 512 and hide the prompt; move the selector down by the same 84 px; show fewer rows
- **Chosen:** The selector ends at y 596. That is 28 px above the ground line, as before. With five rows it begins at about y 308, so it clears the prompt and the entry notice, and it ends above the bottom row at y 654. The UI contract and plan 09-17 say so now.
- **Follow-up:** none

## U-39: One line of an older test about the saved rules
- **Step:** execute 09-09
- **Kind:** technical
- **Question or problem:** Plan 09-09 says that the saved layout holds only the things that do not follow the present rules, and that no test outside of its list may change. The test `Restore_NothingOld_HasNoSavedLayout` of plan 09-03 counts an entry for each thing of the run. Both cannot hold.
- **Options:** keep an entry for each thing; change the line of the test
- **Chosen:** The layout holds only the old things, so "no entry" means "no layout". The test now expects exactly one entry, the one of the changed bow, and it still compares the saved bytes. No behavior that a player can see is behind the old line.
- **Follow-up:** none

## U-40: When an old container may change its size
- **Step:** execute 09-09
- **Kind:** technical
- **Question or problem:** The plan lets the size of a container change between two states only when the container is empty in the later one. In one step a worker can empty an old backpack and another one can fill it again. Then the later state is legal, but the check would stop the run, which is the fault of issue 39 again.
- **Options:** keep the demand; ask only for the mark before and the present size after
- **Chosen:** The check asks for the mark before and the present size after. That the container was empty is proved at the edit itself, because only an empty container gets the present size.
- **Follow-up:** none

## U-41: How a test sees that a restore forgets the camp trials
- **Step:** execute 09-09
- **Kind:** technical
- **Question or problem:** Each edit is now judged by the present rules, so a remembered answer is always the answer of a new trial. No run can show any more that the memory was cleared, also not with a lower present limit, which the plan names as the other way. The test must still fail without `ForgetTrials`.
- **Options:** drop that part of the test; look at the memory itself
- **Chosen:** The test compares the memory of the session before and after the restore. It was run once without `ForgetTrials` and failed. The memory is still cleared, because an earlier clock would keep an old answer for longer than the decision interval.
- **Follow-up:** none

## U-42: A right value that has a slash in it
- **Step:** execute 09-10
- **Kind:** technical
- **Question or problem:** Plan 09-10 says that `Other` of a refusal never has a slash. It also says that `Other` is the expected value for a fixed text. The expected value of eight fields has a slash itself, for example `content/config/time.json` in `regular.openingGraceRef`. Both cannot hold.
- **Options:** cut the folder; show the exact text; give no expected value
- **Chosen:** The exact text, because a host has to type it. It is a name inside the game files and no path of the computer, so N-02 holds. The test allows a slash only when the text equals the value of the shipped file.
- **Follow-up:** none

## U-43: The lower limit that a host sees for "above 0"
- **Step:** execute 09-10
- **Kind:** technical
- **Question or problem:** Some fractions must be above 0 or below 1. The text for a range names two numbers that are both allowed, so it cannot say "above 0".
- **Options:** a new reason; show 0; show 0.001 and 0.999
- **Chosen:** The text shows 0.001 and 0.999. The check itself did not change, so a smaller fraction such as 0.0005 in an old save still loads.
- **Follow-up:** none

## U-44: The rules that keep the reason `Other`
- **Step:** execute 09-10
- **Kind:** technical
- **Question or problem:** Four rules for IDs of the map and the towers fit no exact reason: a control character in an ID, and three IDs that get too long because the game joins them with another ID.
- **Options:** new reasons with new texts; a reason that is nearly right; `Other`
- **Chosen:** `Other`, with the text "This value is not allowed." File, field and value are still exact. Each other reason would tell the host something wrong. The test holds the four cases as a full list.
- **Follow-up:** none

## U-45: An old word in a field that is still used
- **Step:** execute 09-10
- **Kind:** technical
- **Question or problem:** The plan gives `Retired` for a field or a text of an older version. The text of this reason is "This field is not used any more. Remove it." For an old word in `regular.source`, `retaliation.sources` or `rally.shortage` this is wrong: the field must stay, and without it the next error comes.
- **Options:** `Retired` as planned; `Fixed` with the word to use
- **Chosen:** `Fixed` with the word to use. `Retired` stays for old fields and for the old list entry `warnings`, which really have to go.
- **Follow-up:** none

## U-46: The run that the comparison plays
- **Step:** execute 09-25
- **Kind:** technical
- **Question or problem:** The plan compares a played run before and after the change, and says that the run opens no save. In that run nobody of the host is alive in the third night, and the test script stops there.
- **Options:** change the script; stop the run earlier; open the run again at each dusk and dawn, as the real test does
- **Chosen:** Open it again, as `SavedDaysTests` does. Two plays give the same result, and one second less of night changes all six hashes.
- **Follow-up:** none

## U-47: A rig test that is red until the hash chain
- **Step:** execute 09-25
- **Kind:** technical
- **Question or problem:** Task 2 asks for a green `generate.test.cjs` of the rig. This test compares the stored hashes of `items.json` and `combat.json`, and the hashes are repaired only in task 4.
- **Options:** write the two animation files now; change the test; leave it red and say so
- **Chosen:** Leave it red. Only the four hash lines differ in 37 files. The test did not change for this.
- **Follow-up:** task 4 of 09-25 runs the test again after the chain; it must be green

## U-48: The empty shape of the main building
- **Step:** execute 09-25
- **Kind:** technical
- **Question or problem:** The three main tiers in `structures.json` had a `collision` with only a sentence in it. The reader asks for the object and refuses a shape in it.
- **Options:** change two readers so that the object may be missing; keep an empty object
- **Chosen:** Keep the empty object. No reader changes, so old saves load as before.
- **Follow-up:** none

## U-49: What counts as an effect of a field
- **Step:** execute 09-25
- **Kind:** technical
- **Question or problem:** Some fields are read only by a screen or give a text its words, and in some lists only one row has a value that is read.
- **Options:** list exceptions; remove the fields; count screens and texts as an effect
- **Chosen:** A text of the catalog with the same words counts, and so does a screen that the test names with its source file. The rows of a list count as one field. So `descriptionKey` of an item stays, because the inspection hub shows it.
- **Follow-up:** none

## U-50: The one file that refuses unknown fields
- **Step:** execute 09-25
- **Kind:** technical
- **Question or problem:** A new test shows that a run file with a field that the game does not know still loads. This is needed for old saves (D-06). `buildings.json` is strict since phase 7: its reader refuses each unknown field, and an older test asks for exactly this.
- **Options:** make the reader tolerant and change the older test; keep it strict and leave the file out of the new test
- **Chosen:** Keep it strict. No field was ever removed from this file, so every old save loads. The new test covers the other 16 files and says why this one is missing.
- **Follow-up:** whoever removes a field from `buildings.json` must let the reader accept the old field first

## U-51: The sound limits also hold for the sounds of the camp
- **Step:** execute 09-25
- **Kind:** design
- **Question or problem:** The camp has its own player of sounds with the limits of `content/audio/events.json` (24 and 4). A host who sets a lower limit in `presentation.json` would still hear up to 24 camp sounds.
- **Options:** leave the camp player as it is; let it use the lower of both limits
- **Chosen:** The lower of both. With the shipped values nothing changes.
- **Follow-up:** none

## U-52: A documented range with a gap or with another field
- **Step:** execute 09-25
- **Kind:** technical
- **Question or problem:** A documented range has one lowest and one highest number. Some numbers of the game do not fit: 0 loads and the next number is 0.001, or another field decides the limit.
- **Options:** leave such a range out of the test; give the page more columns; use the form `follows` that the campaign tables already have
- **Chosen:** The lowest number is 0 when 0 loads, and the text `follows` names the gap. A range that depends on another field may be inside the measured one, has a `follows` text, and names that field in its relationships. The test checks both.
- **Follow-up:** none

## U-53: A loaded host whose network fails stays on the locked form

- **Step:** execute 09-11, task 3, the locked form
- **Kind:** approval point
- **Question or problem:** the plan and UI 16 send every failed start of a loaded run back to the Load screen with "was not loaded: ...". UI 15 and the design page want the network sentence, the values and Start again when a hosted start cannot open its port. For a hosted run that is loaded, both rules apply.
- **Options:**
  1. Always go back to the Load screen. The text then says that the content of the save is wrong, which is false.
  2. Stay on the locked form with the network sentence. Every other failure goes by the table of the plan.
- **Chosen:** option 2. The save is not at fault, no reason of `load.failed` fits a port that is in use, and the player can press Start again at once. The network failure is known by the `ENET_ERROR:` text of the connection service.
- **Follow-up:** the recovery line of 09-16 gets the same behaviour, because it opens the same form.

## U-54: The settings row names the engine error that it causes on purpose

- **Step:** execute 09-11, task 4, the row `persistence.headless.settings`
- **Kind:** technical
- **Question or problem:** the row holds the port of the host, as the plan asks. The engine then writes "Couldn't create an ENet host." as an error, and the game writes its own line for the failed start. The end of every headless group fails when a process wrote any error.
- **Options:** leave the failed host out of the row; let the end of the group ignore every network error; let the case name the two lines before it causes them
- **Chosen:** the case names the two lines in `expectedErrors`. Each name stands for exactly one line, a named line that never comes is a failure too, and every other error fails the group as before. A self-test proves all of that.
- **Follow-up:** the rows of 09-14 and 09-16 that cause a network failure on purpose can use the same list

## U-55: A lost host after a defeat gives the text with the day

- **Step:** execute 09-12, task 2
- **Kind:** design
- **Question or problem:** the plan says that a guest reads the day of the defeat after `HostLost` and after `HostEnded`, "as today". Today only a host that ends the session gives this text. After a lost connection the guest reads the usual sentence, and `OutcomeCardTests` checks that.
- **Options:** keep the usual sentence for a lost host; show the day for both
- **Chosen:** the day for both, as the table of the plan, the outline and the UI page say. After a defeat the run is over in both cases, so the day is what the guest wants to know. `OutcomeCardTests` checks both reasons now, and every other reason keeps its usual text.
- **Follow-up:** none

## U-56: A lost run with four players says that the camp has fallen

- **Step:** execute 09-12, task 3
- **Kind:** design
- **Question or problem:** the plan lists the states of a row as protocol, release, content, full, ended, open. A lost run with four of four players is both full and lost.
- **Options:** count first, so the row says "Full"; the word of the host first, so the row says "The camp has fallen"
- **Chosen:** the word of the host first. The host already sends "Unavailable" and never "Full" for a lost run, because nobody gets a place there later. "Full" would let a player wait for nothing. The count decides only for a session that calls itself available, for example 2 of 2.
- **Follow-up:** none

## U-57: The row names the host without the word "Host:"

- **Step:** execute 09-12, task 3
- **Kind:** design
- **Question or problem:** the UI page shows "Host: name · 192.168.1.20" in a row. The catalog has no text for it, and the plan allows no new text in code. A new row in the catalog changes both catalogs, the packed text data, its checksums and the approved copy table.
- **Options:** add a key now; write the word in code; show "name · address" until 09-18 adds the other texts of the browser
- **Chosen:** show "name · address". Every fact is there. A session with another port than the usual one shows the port too.
- **Follow-up:** 09-18 adds `lan.host` "Host: {name} · {address}" together with the other `lan.` keys and uses it in `FoundationCopy.Host`

## U-58: A hosted run needs a good session file of this computer

- **Step:** execute 09-12, task 3
- **Kind:** design
- **Question or problem:** the limits for a silent guest come from the present session file, also for a saved run, which brings its own rules. What happens when that file is broken?
- **Options:** use the delivered limits; use the limits of the save; refuse the hosted start and name file and field
- **Chosen:** refuse the hosted start. The specification forbids a silent replacement of a value. The save stays as it is, and the same run can start alone, because a run without a network does not read this file.
- **Follow-up:** none

## U-59: A test guest may send save, load and settings

- **Step:** execute 09-12, task 4
- **Kind:** test
- **Question or problem:** the plan proves the refusal of crafted requests with a C# test, which has no save folder. The criterion asks for equal hashes of the save folder of the host around these requests. The input of the test games only sent known actions.
- **Options:** let the row read the hashes without crafted requests; write a second network client in Node; let the input of the test games send the three names too
- **Chosen:** the input sends `save`, `load` and `settings` too. It exists only in a game without a window that a test started, and not in an exported build. The host refuses them as it refuses every unknown action, so the row proves the way of a changed guest with real processes and real files.
- **Follow-up:** none

## U-60: The self-test for a late native response waits for its stand-in

- **Step:** execute 09-12, extra repair
- **Kind:** failure
- **Question or problem:** the first part of `InspectionReset_AfterFailedStep_RestoresFixtureAndBaseline` failed once in `basic.repository` with "condition not reached". It gives a snapshot 150 ms. The stand-in for the debugger connects over a real socket. When it is not known within this time, the snapshot ends before it sends its request, and the test waits in vain for the second one. Proof: with the `set_pid` frame sent 200 ms late, the old test fails each time with the same message.
- **Options:** a longer limit; repeat the test; start the short limit only when the stand-in is known
- **Chosen:** the test waits until the observer has the `set_pid` frame, and then the 150 ms start. With the same delay of 200 ms it passes. It is as exact as before: when the observer forgets an expired request on purpose, the test fails with "the reset request receives its own response", actual 1 and expected 2. The whole file passed 10 times in a row with 218 tests each.
- **Follow-up:** none

## U-61: Escape leaves the LAN screen while the address field takes letters

- **Step:** execute, repair after 09-12
- **Kind:** design
- **Question or problem:** since 09-12 the LAN screen opens with the focus in the address field when no session is known, as the UI contract says. The field takes letters at once. The first Escape then only ended the typing, and the player saw no change. The row `persistence.headless.list` waited there for the main menu.
- **Options:** open the field without typing, so the player presses Enter before he writes; two presses of Escape; one Escape leaves the screen
- **Chosen:** one Escape leaves the screen. The contract says that Escape goes back one step on a start screen, and the player can still write an address without another key. The name field of the main menu stays as it is: there Escape ends the typing.
- **Follow-up:** none

## U-62: What `SessionEntry.Of` says when nobody came in

- **Step:** execute 09-13
- **Kind:** design
- **Question or problem:** the plan gives `SessionEntry.Of` a plain `EntryKind`. The host of a new run did not come into anything, and a player who has left has no entry.
- **Options:** a fifth kind; an error; null
- **Chosen:** null for both. A new run then shows no sentence, as the plan wants, and no reader has to know a kind that no text belongs to.
- **Follow-up:** 09-14 adds the waiting player, who has an entry without a survivor.

## U-63: The run name in the first message to a guest is short

- **Step:** execute 09-13
- **Kind:** design
- **Question or problem:** a run name can hold 40 letters, and one letter can be many bytes. The first message has a fixed size limit, and a name over it would end each join.
- **Options:** refuse such a name on the settings screen; a higher limit; cut the name for the guests only
- **Chosen:** the guests get at most 40 letters and 160 bytes, cut between letters. The host, its saves and the list keep the whole name. A run without a name uses the label of its host.
- **Follow-up:** none

## U-64: Which sentence stands after a death

- **Step:** execute 09-13
- **Kind:** design
- **Question or problem:** a player can load or join a run in which its own survivor is dead and nobody was free. It sees the card with Respawn first. The first control after it is then also the first one of this entry.
- **Options:** the sentence of the entry; the sentence of a respawn
- **Chosen:** the sentence of a respawn, "You now control Survivor 5." The player has seen the death on the card and pressed Respawn itself, so nothing needs an explanation. The sentence of the entry stands only when the control is the first thing the player gets.
- **Follow-up:** none

## U-65: An exit from an older save does not delete the exit save of a later day

- **Step:** execute, early review after 09-13
- **Kind:** design
- **Question or problem:** D-05 says that the next exit of a run replaces its exit save. D-07 says that loading an older save keeps the newer saves of the run. Both meet when a host leaves on day 12, loads a save of day 4 to look at it, and leaves again. Today the exit save of day 12 is then deleted without a question, and up to one day of play is lost.
- **Options:** follow D-05 to the letter; a warning on the Leave page; keep an exit save that is further in the run than the new one
- **Chosen:** a new exit save replaces every older exit save of its run that is not further in the run than itself. One that is further stays until the run has passed it or the player deletes it. This keeps the newer save, as D-07 asks, and in normal play a run still has one exit save. Keeping a file can be undone, deleting it cannot.
- **Follow-up:** the final report names this to the creator, because it narrows D-05.

## U-66: An early review, and which of its findings are repaired before 09-24

- **Step:** execute, early review after 09-13
- **Kind:** scope
- **Question or problem:** four faults of this phase were found by chance after 09-12. Two fresh reviewers read the code up to `1e8237d7`. They found no P0, two P1, five different P2 (one by both) and 21 P3. The planned review is in 09-22, and later plans build on this code.
- **Options:** repair everything in 09-22; repair the P1 and P2 now; repair everything now
- **Chosen:** P1, P2 and the small P3 with a clear repair are repaired by fresh agents right after 09-14. The missing save with a watching guest is Task 3 of 09-14. The points about joining go to 09-15, the text for a lost host goes to 09-18, and the rest goes to the review of 09-22. The review of 09-22 stays as planned. LAN discovery keeps the network adapters of the game start. That fault is older than the phase, but the LAN screen of this phase says "Refresh to search again", so it is repaired here and gets no issue.
- **Follow-up:** 09-15, 09-18, 09-22

## U-67: What an error in the step of the world may block

- **Step:** execute, early review after 09-13
- **Kind:** design
- **Question or problem:** when the step of the world fails in each frame, the saves and the way out behind it never run. Leave, Quit and closing the window then wait for ever. No shipped file is known to cause such an error.
- **Options:** swallow the error and end the run; let the saves and the way out run and pass the error on as before
- **Chosen:** the saves and the way out run in each frame, also after an error in the step, and the error still reaches the log and the tests. The player can always leave. No new text is needed.
- **Follow-up:** none

## U-68: The play of three days gives its guests the first free survivor again

- **Step:** execute 09-14
- **Kind:** failure
- **Question or problem:** `SavedDaysTests` fails since `e1c79e0a` of 09-13, and nobody ran it after that commit. Its script opens a save at each dusk and dawn and lets the guests join again. It counted on the first free survivor for each of them. Since 09-13 a guest gets its own survivor back, here a warrior of the third night. The camp is then weaker, and the host dies 4 seconds before the script needs it alive.
- **Options:** change the run; other times in the script; let the run remember the first free survivor before each join
- **Chosen:** the last one. The run does what R14 wants, so the script was out of date and not the game. A play of the older commits showed it: `3819d678` passes, `e1c79e0a` fails, and the survivors of this play are the same with and without the draw of this plan. No check and no limit of the test changed. `SessionReturnTests` proves the return to the own survivor.
- **Follow-up:** none

## U-69: A lost run may hold a player who has no survivor and does not wait

- **Step:** execute 09-14
- **Kind:** design
- **Question or problem:** the plan lets a player be in a saved state without a lease when it has lost a survivor, when it waits in the queue, or when nobody of the camp lives. A run is also lost when the main building falls. Then people still live, and the queue is emptied for good. A player who watched at that moment fits none of the three.
- **Options:** keep the queue of a lost run; accept such a player when the run is lost
- **Chosen:** the second one. The queue of a lost run stays empty, because nobody gets a survivor any more, and the check asks the outcome of the run. A lost run is never written to a file, so this concerns only the state in memory and its checks. No older save is refused by it.
- **Follow-up:** none

## U-70: The join row takes four survivors out of a real save

- **Step:** execute 09-14
- **Kind:** failure
- **Question or problem:** the plan starts the row `persistence.headless.lan.join` with `startingSurvivors` 2 in the private copy of `run.json`. The game refuses this file, because `RunDefinitions` accepts exactly six. With six survivors four players never use them up, so nobody would have to wait.
- **Options:** let the game accept two starting survivors; kill four survivors in the row; take four survivors out of a save
- **Chosen:** the last one. The host saves a new run, and the row writes the same save without four of the people and their clothes as the next manual save. The game loads it with all its checks. No rule of the game changes for a test, no file of the project copy changes, and `reset` has nothing to restore.
- **Follow-up:** none

## U-71: The header of a save names how long the run was played

- **Step:** execute, repairs after the early review
- **Kind:** design
- **Question or problem:** U-65 compares how far two exit saves are in the run. The header has the day and the night, but not the time of the run. Inside one half of a day it could not tell which save is further.
- **Options:** compare only the day and the night; read the whole content of the old save; a new field in the header
- **Chosen:** a new field `elapsed` in the header, in milliseconds. `docs/architecture/saves.md` allows a new header field, and an older game ignores it. `format`, `compatibility` and the inner version stay. A save without the field loads as before and is judged by its day and night; inside the same half of a day it counts as passed. An exit save of another release is not damaged, so it stays while it is further. One that another program locks right now stays too, and the next exit looks at it again.
- **Follow-up:** none

## U-72: The same error of a running world is told once

- **Step:** execute, repairs after the early review
- **Kind:** design
- **Question or problem:** U-67 lets the saves and the way out go on after an error of the world, and the error must still reach the log. A world that fails once mostly fails in each frame, which would write many log lines in each second.
- **Options:** tell every error; tell none after the first; tell each different error once for each run
- **Chosen:** the last one. Two errors are the same when their kind and their text are the same. A run tells at most 16, because an error with a changing number in its text would never end. The next run tells them again.
- **Follow-up:** none

## U-73: The number of a save when the last number is taken

- **Step:** execute, repairs after the early review
- **Kind:** design
- **Question or problem:** the next save has the highest number plus one. A person can put a file with the number 99999999 into the folder, and then the run could never be saved again.
- **Options:** name the file in the message; take the highest free number and count down; go on after the highest number that has a free one behind it
- **Chosen:** the last one. The numbers of the real saves still grow in the order of their time, which the autosaves need: the one with the lowest number goes first. An autosave with a higher number than the new one is not from the game. It is never deleted by a save and takes no place of a real autosave.
- **Follow-up:** none

## U-74: What an error of a session that says goodbye may block

- **Step:** execute, repairs after the early review
- **Kind:** design
- **Question or problem:** U-67 covers an error of the running world. A session that closes can fail too: its farewell cannot be sent, or its connection fails in each frame. Then it never counted as closed, and Quit, New run and Load a save waited for it for ever. How long may it stay?
- **Options:** close it at the first error; let it wait as long as it always may, and close it then
- **Chosen:** the second one: at most 1.5 s for a host and 0.25 s for a guest, as without an error. One bad message must not cut the farewell to the other guests. The errors go the way of U-72. Each session tells the same error once and at most 16. When different errors come in one frame, they come out together as one error that holds them all.
- **Follow-up:** none

## U-75: When the game looks for new network adapters

- **Step:** execute, repairs after the early review
- **Kind:** design
- **Question or problem:** The LAN search kept the network adapters of the game start. A network that came later was never used. To read the adapters took 140 ms on the development PC, and up to 660 ms. When may that happen?
- **Options:** in each frame of the LAN screen; only with Refresh; with Refresh, at the start of a hosted run and every few seconds while it is open
- **Chosen:** the third one, every 5 seconds, always on another thread. A guest presses Refresh or opens the LAN screen again. A host has no such button, so its game looks by itself. A search that nobody uses reads nothing.
- **Follow-up:** none

## U-76: Which name of a run the LAN list shows

- **Step:** execute, repairs after the early review
- **Kind:** design
- **Question or problem:** An advert with a line break in a name is dropped now. A changed save or profile can hold such a name, and then the own run would vanish from every list. A very long name could also make the message too long, and then it was not sent.
- **Options:** send the name as it is; clean and shorten it at the host
- **Chosen:** the second one. The list shows the same name that a guest reads after joining: one line, at most 40 letters and 160 bytes, and the name of the host when nothing is left. The form allows no more than 40 letters, so only names of letters with many parts look shorter than before.
- **Follow-up:** none

## U-77: What a driver does when a guest lets go of a held key after a silence

- **Step:** execute, plan 09-24, final runs
- **Kind:** test
- **Question or problem:** Since this plan a guest lets go of everything when its host is silent for more than 2 s, and its survivor stands until a new press. Two LAN rows failed because of this. Their driver held the key and waited, and in `campaign.headless.lan.waves` the PC was not busy. The host published 26 states in that time, and the guest got all of them 2.5 s later. So the connection stood still, and the notice was true. Page 09-14 names such a stall too, before this rule existed.
- **Options:** run the rows again until no stall comes; let the game press held keys again by itself; let the driver press again, as a player does
- **Chosen:** the third one. The second one is against the plan. The driver presses only after a silence that the guest really read in its records, three times at most in a wait of `move`, and writes a line `HOST_SILENT` each time. A walk that stops for any other reason still fails.
- **Follow-up:** the stall of the connection itself needs its own look. The summary of 09-24 has the draft of an issue.

## U-78: How the host sends states without the throttle of the network library

- **Step:** execute, between plans 09-24 and 09-15, the stall of the connection
- **Kind:** design
- **Question or problem:** A guest got no state for 2 to 5 s although both programs ran. The network library has a throttle of its own. When a receipt takes longer than in a calm time, the throttle falls, and at zero the library throws away 31 of 32 states and sends only one reliable message in a round trip. A host or a guest with slow frames is enough for this. The library measures anew only every 5 s, so the state stays for that long. The measurement is in `09-EARLY-FINDINGS.md`.
  A world that does not fit in one message had a second fault. It came in reliable parts. A guest stands for 1.5 s while it builds its world, and after that the library repeats a lost part only after up to 3.8 s. Everything behind it waits.
- **Options:** let the throttle fall more slowly; measure anew more often; switch the throttle off; switch it off and let the host send less on a slow way. For a large world: keep the reliable parts and limit how many are on the way; send the parts like single states
- **Chosen:** the fourth one, and for a large world the last one.
  - The throttle never falls. Both sides set this for each connection.
  - The host sends a new state to a guest only after a quarter of the round trip for each message of the last state, and after 250 ms at the latest. For a single state nothing changes up to a round trip of 64 ms. A skipped state is no loss, because the next one is newer.
  - No part of a world is a reliable message any more. The guest confirms each whole world with the message `ack`, which it already sends for its first state. For a later world this message is not reliable, so a lost one holds back nothing. When it confirms none for 250 ms and for four worlds, the same world goes out again, and the guest keeps the parts that it has. Each fourth time it is the newest world all the same.
  - A guest that just came in builds its world and reads nothing for 1.5 s or more. When it gives no sign of life for 750 ms, it gets a state only each 250 ms, until its first sign. Its buffer holds 256 KiB. States filled it, and then the library threw away the reliable messages behind them. The rule holds only for this first time. A form for every silence was measured too, and it was wrong: a sign of life can get lost itself, and then the host slowed down for a guest that was playing. That guest got no whole world for up to 2.4 s.
  - The form of the messages is the same, so the protocol stays at 9.
  - The first and the second option only make the stall shorter. Without the throttle and without a pace of its own a weak link breaks down: with 300 KiB/s for three guests one guest got no state for 5.4 s. With a limit for reliable parts one guest still waited for 7.0 s on a link with 5 % loss.
  - One old assertion changed its meaning with this: `PublicFrames_Oversized_InstallTogetherWithoutDelayingPrivateFencing` said that the parts are reliable messages, and now it says that they are not.
- **Follow-up:** this takes back U-77. The drivers no longer press a held key again. A guest that reads "The host does not answer" now fails its row with `HOST_SILENT`, unless the row stopped the host on purpose and said so with `silenceExpected`.

## U-79: The number of the LAN protocol after the merge of dev

- **Step:** execute, between plans 09-24 and 09-15, the merge of dev
- **Kind:** design
- **Question or problem:** Phase 9 and pull request 63 both changed the messages and both took the number 9. Two programs with the same number would try to play together and fail in the middle. dev also searches the LAN with its number, `KZ9?`, and phase 9 searches without one, `KZ?`.
- **Options:** keep 9; take 10. For the search: with the number, as in dev; without it, as in phase 9
- **Chosen:** 10, and the search without a number. A search with a number finds only games of the same version, and then the list cannot show the others with their reason, as E-39 of the phase specification wants. Section 17.14 keeps its text, and section 17.15 says what replaces it.
- **Follow-up:** none

## U-80: The strike of each hand in a save

- **Step:** execute, between plans 09-24 and 09-15, the merge of dev
- **Kind:** design
- **Question or problem:** In dev a save holds only the interval of the whole body. After a load both hands waited for it, so a knife could wait for the interval of a club, and the wait of a weapon that had changed the hand was lost. A loaded run must go on like the saved one. No save of phase 9 has been given out yet.
- **Options:** leave it out, as in dev; save the strikes and let an old save without them load; save them as fields that every save must have
- **Chosen:** the third one. The run part has `StrikeHand`, `LeftStrike` and `RightStrike`, and its version stays 3. The load refuses a strike of the future, an interval that no weapon has, the number of an item that the run never gave out, and hands that do not agree with the last strike of the body. The item itself may be gone, because a player can drop or lose a weapon right after its strike.
  - The drawn bow and the open bag stay out of the save, because nobody holds the button after a load. No arrow leaves the bow and none is lost.
  - One old test said the opposite and was changed: `SurvivorsHandTests.Save_HandStrike_KeepsOnlyTheBodyInterval` is now `Save_HandStrikes_ComeBackExactly`. The old one struck with the right hand and let both hands wait until 900 ms after the load. The new one strikes with both hands, and each is ready at its own time, 800 and 900 ms.
- **Follow-up:** none

## U-81: Where the rule files of a run begin to count

- **Step:** execute 09-15
- **Kind:** design
- **Question or problem:** the plan lets `RunFlow.Step` call `Rules.Use` before the world shows, and the end of a run call `Drop`. An own run does not wait for `Step`: `RunFlow.Begin` shows its world at once. With the call only in `Step`, its first picture would be drawn with the files of the game.
- **Options:** two calls in `RunFlow`; one call in `RunStage`, directly before the world is made, and `Drop` in `RunStage.Clear`, after it is gone
- **Chosen:** the second one. There is only one place that makes a world and one that removes it, so no way into a run can miss it. `RunFlow` gets no new line for it.
- **Follow-up:** none

## U-82: A wrong part of the rule files ends the join and is not only dropped

- **Step:** execute 09-15
- **Kind:** design
- **Question or problem:** a message with a wrong form is counted and dropped before anybody sees it. A guest would then wait for the missing file until its time limit and read a text about the address. The plan wants the join to end at once with "This attempt has ended. Join again."
- **Options:** let the check of the message refuse it and look at the gap in the next part; let the message pass and check its content where the files are collected
- **Chosen:** the second one. The check of the message looks only at the identity and the head. `DocumentParts` checks everything else and gives the reason. A host that receives such a message counts it as before.
- **Follow-up:** none

## U-83: The record of a join has `Progress` and not `Stage`

- **Step:** execute 09-15
- **Kind:** design
- **Question or problem:** the plan names the field `persistence.Join.Stage`. The campaign has a hidden fact with the name `Stage`, and the check for secrets refuses every member with that name in the record of a guest.
- **Options:** take the field out of the check; use another name
- **Chosen:** the second one. The field is `persistence.Join.Progress` with the values `None`, `Connecting`, `Receiving` and `Ready`. The check stays complete. The type in the code is still `JoinStage`.
- **Follow-up:** plan 21 uses the name `Progress`

## U-84: The reason of a failed join and the address of a chosen session share one place

- **Step:** execute 09-15
- **Kind:** design
- **Question or problem:** after a failed join the focus now goes to the list. A focused row shows its name and address in the place where the reason stands, so both texts would lie over each other. The list is made again when a host changes its number of players, and this would happen then too.
- **Options:** move one of the two lines; show only one of them
- **Chosen:** the second one, because the screen keeps its layout. The reason stays while the same session is chosen. When the player chooses another session, the reason goes and the address of the new one shows.
- **Follow-up:** none

## U-85: What "with their world still there" means for a guest whose host is silent

- **Step:** execute 09-15
- **Kind:** test
- **Question or problem:** the first run of `persistence.headless.lan.loss` failed with "guest-1 lost its world before the end". The connection breaks about 5 s after the kill of the host, and from then on the record of the guest has no data of the run. The guest waits about 3 s more for the loss limit.
- **Options:** keep the data after the connection is gone; let the row judge what the player sees
- **Chosen:** the second one. The picture did not change in these 3 s: the same screen, actors, camp art and camera. That the data goes is delivered behavior, and `OutcomeCardTests.AfterDefeat_ConnectionDrops_KeepsTheDefeat` asks for it. The row now counts a record without a drawn world before the end. The noted record before the kill needs data and picture, and after the end neither may be there.
- **Follow-up:** none

## U-86: What happens to the settings of a profile whose ID gives no folder

- **Step:** execute 09-16
- **Kind:** design
- **Question or problem:** the plan says that nothing is restored and nothing is written without a folder. When a player goes from a good profile to one whose ID was changed by hand in the profile file, the settings of the good profile would then stay in use, and the next change would go into the file of the good profile.
- **Options:** keep the old settings and their file; go back to the files that all profiles shared, and never write them
- **Chosen:** the second one. `LocalSettingsFile` knows the shared folder. When its own folder is the same one, it only reads. So no write can reach the two shared files, also not in the time before a profile is chosen. The game never makes such an ID.
- **Follow-up:** none

## U-87: Which ends of a run count as normal for the recovery line

- **Step:** execute 09-16
- **Kind:** design
- **Question or problem:** the plan names two places that end the record: the way out and the defeat. A session of the own run could also be gone without either, and the plan does not say what the main menu shows then. Today no error can end an own run, so this is only a safeguard.
- **Options:** treat it as a normal end; treat it as an end that was not normal
- **Chosen:** the second one. Only the way out and a defeat delete the record. When the main menu shows and the record is still held, the line offers the last save at once, without a new start of the game. The end of the process lets go of the file and keeps it for the same reason.
- **Follow-up:** none

## U-88: Where the focus goes after Back from the form that the recovery line opened

- **Step:** execute 09-16
- **Kind:** interface
- **Question or problem:** plan 11 sent the focus to New solo run, because the button did not exist yet. The UI contract says that the focus goes to the button that opened the screen and names Load last save. The plan names New solo run beside the failed load.
- **Options:** New solo run after both; Load last save after Back, New solo run after a failed load
- **Chosen:** the second one, as the UI contract says. When the line is gone by then, the focus goes to New solo run. The last line of the test `Back_ByOpener` was changed for it.
- **Follow-up:** none

## U-89: Names in the frame record of the recovery line

- **Step:** execute 09-16
- **Kind:** technical
- **Question or problem:** the plan names `persistence.Recovery` with Run, Day, Sequence and Hosted. `Day` is also the name of a hidden fact of the campaign, and the record of a guest who has an offer of his own would then fail the check for hidden facts.
- **Options:** keep Day and add an exception to the check; use another name
- **Chosen:** `SavedDay`. The check stays as it is.
- **Follow-up:** the plans that read this record use `SavedDay`

## U-90: What the buttons of the mouse do while the target selector is open

- **Step:** execute 09-17
- **Kind:** interface
- **Question or problem:** since pull request 63 each action can have a button of the mouse. The contract names only a click on a row, a click beside the list, and the keys.
- **Options:** close the list with every button beside it; let only the left button point, and give the other buttons what their action has as a key
- **Chosen:** the second one. The left button always points: at a row, or beside the list, which closes it. That also holds when the player gave it to an action. Another button chooses the focused row when Interact has it, and walks when a direction has it. Every other press is taken without an effect, so the button of the left hand neither attacks nor closes the list. The wheel scrolls.
- **Follow-up:** none

## U-91: The hint that the smoke expects at the start of a run

- **Step:** execute 09-17
- **Kind:** technical
- **Question or problem:** the plan says that `tools/game-tests/headless.cjs` does not change. But `basic.headless` compares the hint in the world word for word at two places, and since task 3 the hint gives the number of the targets there. At the start of a run the rally, the barracks place and people are in reach. The old text at that place was "Shared stash out of reach.", because the hint was silent when a rally won the key.
- **Options:** take the number out of the hint at the start of a run; change the two expected texts of the smoke
- **Chosen:** the second one. The game does what the contract asks for: the hint never hides that E asks. The smoke still compares both texts word for word, with 3 things at the start and 4 at the border of the camp. Nothing else in the file changed.
- **Follow-up:** none

## U-92: How two players use one rally in the same moment

- **Step:** execute 09-17
- **Kind:** technical
- **Question or problem:** `campaign.headless.lan.orders` lets two players press E at one rally together. A tower is in reach there too, so E now opens a list for both. When each player opened his list and chose his row alone, the keys of the two could be far apart.
- **Options:** let each player do all his keys at his own pace; let both open the list and go to the row first, and press the last key together
- **Chosen:** the second one. So the two requests are as close together as before. A list that is still open after the answers is closed with Escape, because an offer that changed cannot be chosen for a second.
- **Follow-up:** none

## U-93: The number of targets is no news in a silent game

- **Step:** execute 09-17
- **Kind:** technical
- **Question or problem:** `campaign.headless.retaliation` proves that nothing tells a player about a coming retaliation. It names every new value of the record. It failed on `campaign.Targets.Count=1`, because the last person near the main building had left.
- **Options:** take the number out of the record; excuse all of `campaign.Targets`; excuse only the number
- **Chosen:** the third one. The judge already excuses what lies in reach of the own body, such as the list of near people, and the number is counted from that. A list that opens, a row in it and a rally in reach are still news, and a new self-test holds that.
- **Follow-up:** none

## U-94: A single word in code is judged by its place, and the rest was read once

- **Step:** execute 09-18, task 1
- **Kind:** technical
- **Question or problem:** no rule can say whether a single word such as "Survivor" is a text or the name of a field.
- **Options:** judge every word in a permanent test; judge a word only by the name of the variable that takes it, and read the others once
- **Chosen:** the second one. The scan in `basic.repository` finds a word in a variable such as `title` or `note`. The other words (587 at the first commit) were read once at their places, and the judgement stands in `09-18-words.json`. Most of them are names of fields, nodes and codes, so a permanent list would only cost work.
- **Follow-up:** plan 09-19 runs `--words` again after it moved the inventory

## U-95: The shipped key marks in catalog texts stay a fixed notation

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** `ControlCopy.Current` finds marks such as "E: " and " (M)" in a text and puts the button of the player there. That reads words of a text.
- **Options:** a placeholder for the button in each row; keep the marks
- **Chosen:** keep them. They are a notation of the catalog and no decision about a meaning. A test runs over both catalogs: each row with a mark changes when the key changes.
- **Follow-up:** none

## U-96: The keys follow the code of today and not the table of the plan

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** the plan was written before pull request 63, which changed hands, controls and HUD. Some texts of its tables do not exist any more, and the code has others.
- **Options:** write the rows of the table; write a row for each text that stands in the code
- **Chosen:** the second one. The words did not change except where the plan says so. The summary names the keys that differ from the table.
- **Follow-up:** none

## U-97: A catalog without one of the new keys is refused at the start

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** the plan proves the used keys with the scan. A damaged file on the computer of a player can still miss one.
- **Options:** ask only the scan; add the new keys to the list that the reader checks at the start
- **Chosen:** both. The keys stand in `PlayerCopyIds.All`. A missing one ends the start with `CAMP_COPY_MISSING` and not a run in its middle.
- **Follow-up:** none

## U-98: After a defeat only a host that said goodbye "ended the session"

- **Step:** execute 09-18, task 2
- **Kind:** design
- **Question or problem:** B-16: since U-55 a guest reads "The host ended the session." also when the connection was lost. Can the guest tell the two apart?
- **Options:** a neutral text for both; the neutral text only for the lost host
- **Chosen:** the second one. The guest can tell them apart: a host that ends a session sends the message `end`, and the guest gets the reason `HostEnded`. `HostLost` comes only from silence or from a connection that is gone. When the goodbye itself is lost, the guest reads "The camp fell on day N. The session is over.", which is also true. This changes the words of U-55 for the lost host. The day stays.
- **Follow-up:** none

## U-99: A service gives the key of its fault, and the record keeps the words

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** `FailureReason` of the profiles and of the LAN list was a text. As a key it would change the frame record and could show on a screen.
- **Options:** record the key; record the text
- **Chosen:** record the text. The pane and the record both ask `FoundationServices.Explain`. The first name of a profile and of a session with no name in the settings come from the catalog once and are data after that. Nothing of this goes over the network, so the protocol stays 10.
- **Follow-up:** none

## U-100: The first record of a run names the player by the ID until the name is known

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** `SessionOpening` put the text "Player 1" into the first record of a run.
- **Options:** a row of the catalog in core; the ID of the player
- **Chosen:** the ID, as the plan says. The publisher puts the name of the profile there before anything shows. A save holds this field too, but nobody reads it: a loaded run takes the name of the profile. The form of a save does not change, and older saves load as before.
- **Follow-up:** none

## U-101: The HUD keeps the status of a refused action and not its words

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** `BlockedNotice` gave a text, and the panes looked at its first words ("Too much", "Not enough") to choose the part that gets the warning colour.
- **Options:** keep the text and add a code beside it; keep only the kind and the status
- **Chosen:** only the kind and the status. `HudNotices` gives the key and the marked part, and `HudCopy` gives the words of the codes and of the hint about the place. So another language marks the same part. The words of the coordinator about the place moved to `HudCopy.World`, because the coordinator has no catalog.
- **Follow-up:** none

## U-102: Two rows without a use are gone again

- **Step:** execute 09-18, task 2
- **Kind:** technical
- **Question or problem:** `menu.profile.number` and `menu.profile.playing-as` were written with the first commit. No code asks for them: the row and the line of a profile have whole texts, and the scene no longer needs a text before the list opens.
- **Options:** keep them; remove them
- **Chosen:** remove them. A text that nobody shows must not be translated.
- **Follow-up:** none

## U-103: The merge of dev gets protocol 11 and section 17.16

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** technical
- **Question or problem:** Pull request 64 (living fights) and phase 09 both raised the LAN protocol to 10 and both wrote a section 17.15 of the specification, with different content.
- **Options:** keep 10 for one of the two; go to 11 | keep our number 17.15; move ours behind that of dev
- **Chosen:** protocol 11, because a build of dev and a build of this branch both say 10 and would not understand each other. The search still asks `KZ?` without a number (U-79), so an older or newer host is seen and named. Section 17.15 stays the living fights. The rules of phase 09 are section 17.16 now, and every link, quote and check sum that meant ours names 17.16. Section 17.16 says which two sentences of 17.15 it replaces: the version with `KZ10?`, and "Nothing new is saved".
- **Follow-up:** none

## U-104: A save holds what a fight still does to a body

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** design
- **Question or problem:** Living fights brought eleven new values of a survivor or zombie. On dev no save holds them. In phase 09 a player saves at any moment, also in the middle of a fight. Which values must a save hold?
- **Options:** none, as on dev; all; only those that still do something
- **Chosen:** only those that still do something: the end of a stagger, the fall with its time, its side and its end, the blow that a zombie winds up, and the last shove. Without them "save, load" would raise a player that lies, stop every blow in the air and make the shove ready. Not saved: the last hit, the number of hits, the way of the pushes and the time of the last landing, because they are only for pictures; and the heavy blow of a player, because nobody holds the button any more after a load, as with a drawn bow (reason corrected in 09-22, the control itself goes on). Its stamina and its wait stay paid. The six values stand in the field `Fight` of a survivor, which every save must have; it is `null` for a body that no fight touched. The load refuses what the rules cannot give: a stagger longer than the longest one, a fall in the future, without a side or with another end, a blow of a dead, fallen or staggering zombie or at another time than its wind-up gives, a shove of a zombie. So no changed file can hold a body for ever. A time that is over is accepted and holds nobody.
- **Follow-up:** none. The version of the run part stays 3 and the format stays 1: no save of phase 09 has been given to a player yet (compare U-80), so no older save lacks the field.

## U-105: The block `blood` stands alone in the presentation file

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** technical
- **Question or problem:** The numbers of the blood used three fields that phase 09 had removed because nothing read them: `effects.spitColor`, `effects.bloodParticles` and `effects.dismemberment`. Their description stood inside `presentation.json`, which was allowed 2 MiB for it.
- **Options:** bring the block `effects` back; put what has an effect into `blood`
- **Chosen:** the second one. `blood.acidColor` is the colour of a bloater and `blood.drops.limit` the most drops at once, both with the values of dev. A switch for lost limbs does not come back, because nothing would read it. The block follows the rules of the client files: a wrong value stops the start and names the file and the field. The description stands with the other session files in `fields-session.json`, so `presentation.json` may have 1 MiB again like every other document.
- **Follow-up:** none

## U-106: The page "Picture" belongs to the profile and stands in both menus

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** design
- **Question or problem:** On dev the two switches (blood, hit pause and camera kick) belong to the computer, and the start menu has its own button for them. In phase 09 volumes and buttons belong to the profile, and the start menu has one page "Settings".
- **Options:** one file for the computer; one file for each profile
- **Chosen:** one file `picture.json` in the folder of each profile, like the volumes. A file from before, which all profiles shared, gives each profile its first values and is never written. A damaged file gives the shipped values to its own profile only. "Picture" is an entry of the page "Settings" in the start menu and of the menu in a run. The page says whose switches they are. The texts are rows of the catalog.
- **Follow-up:** none

## U-107: The amount of blood follows from the rules of the run

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** technical
- **Question or problem:** The effects work out the lost health from `combat.json` and `zombies.json`, because the host does not send it. On dev they read the files of their own computer.
- **Options:** the own files; the files of the run
- **Chosen:** the files of the run through `RuleCache`: on a guest those of its host, after a load those of the save. The numbers of `blood` itself are pictures and stay those of the own computer.
- **Follow-up:** none

## U-108: Heavy blow and Shove wait without a button when an old key file uses Ctrl or F

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** design
- **Question or problem:** Two new actions have the shipped buttons Ctrl and F. A player may have given these to another action of the world before.
- **Options:** take the button away from the old action; find another free button; leave the new action empty
- **Chosen:** leave it empty. The button that a player chose stays where it is. The page "Controls" shows the empty field and names the action without a button, and "Reset to defaults" gives both. Ctrl for the quick move in the inventory is no conflict, because it counts only in a panel.
- **Follow-up:** none

## U-109: Two saved scenes meet the living fights

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** technical
- **Question or problem:** Two tests of saves need a fight with a known end. In the joined fights a portal fell before the squad was back (`SavedDaysRun`). In steps of five seconds two archers without arrows and four zombies walked past each other for a whole day, so the main building did not fall in time (`RunResumeTests`, scene `squad`).
- **Options:** weaken the checks; change only the scene
- **Chosen:** only the scene. The portal gets its health back also at the recall of the squad. The run of the squad goes through the same game day in steps of one second. All checks stay as they were. The game itself steps every few milliseconds, so nobody walks past anybody in play.
- **Follow-up:** none

## U-110: A fight scene of the drivers is left without a save

- **Step:** execute, between task 2 and task 3 of plan 09-18, the merge of dev
- **Kind:** technical
- **Question or problem:** The scenes `fight-brute`, `fight-group` and `fight-club` of dev have zombies but no campaign. The checks of a save refuse such a state, so the exit save failed and the drivers could not leave the run. The first headless run lost all twelve `survivors.headless` rows because of it.
- **Options:** let the save checks accept zombies without a campaign; give the scenes a whole campaign; leave these scenes through "Leave without saving"
- **Chosen:** the third one. The checks stay strict, and with a campaign the zombies would walk and waves would come. The shared way out (`run-menu.cjs`) asks for the name of the scene. In exactly these three scenes the exit save of a solo player or host must fail, and the driver takes the third choice of that page. In every other scene a failed exit save is still an error.
- **Follow-up:** none

## U-111: The fonts of the computer are switched on in the game, not in the shared theme

- **Step:** execute 09-18, task 3 (issue 51)
- **Kind:** design
- **Question or problem:** A name in Chinese, Japanese or Arabic letters shows boxes in the run screens. The engine asks the fonts of the computer only when the packaged fonts allow it, and the packaged theme forbids it. The inspection hub uses the same theme, and its pictures must be equal on every computer.
- **Options:** change `InspectionTheme.tres`; change `project.godot`; add font files for more scripts; set the switch in the game after the theme is loaded
- **Chosen:** the last one. `StyleFonts.Allow` sets it at the two places of the game that load the theme, and it does nothing while a hub is open (`HubResources.IsOpen`). The theme file and `project.godot` stay as they are, and no font file is added (U-16). A computer without a font for a script still shows boxes.
- **Follow-up:** the picture on a real screen belongs to plan 22; plan 23 closes issue 51

## U-112: The page of the fields lists the texts that the game takes at one field alone

- **Step:** execute 09-18, extra task B (R11, DATA-02)
- **Kind:** design
- **Question or problem:** The page `docs/content/fields.md` named only the shipped text as allowed, or nothing. For most fields this is right, because the game refuses every other text. For 202 text fields any text loads, and for 48 others more than one name loads (without the 21 buttons).
- **Options:** list all names that could ever stand in a field; list the names that load there while all other fields stay as shipped
- **Chosen:** the second one, because the readers of the game decide it and a test can prove it. Rows that belong together must change together, and the related fields stand beside the list. Where any text loads, the page says "any text", and it names the only texts with an effect when there are some. The two files of one computer list every button, because a player reads them there; a button that another action has is refused.
- **Follow-up:** none

## U-113: The picture of an item follows from its ID, not from the name of the icon in the item file

- **Step:** execute 09-18, extra task B
- **Kind:** bug
- **Question or problem:** The game loads any text for `appearance.canonicalIcon` in `items.json`. With another text the inventory, the HUD and the food page stopped with the error `INVENTORY_ICON_ID` at the first picture of this item. A save holds the name too, so the check at the load is the wrong place for a refusal (D-06).
- **Options:** refuse another name at the load; do not compare the name when a picture is drawn
- **Chosen:** the second one. The table of the pictures has one row for each item ID, so the name decides nothing. The page says that any text loads. The comparison of the shipped files stays in the content row `data.items-combat` and in the inspection hub.
- **Follow-up:** none

## U-114: The hash chain is a tool of the repository

- **Step:** execute 09-18, extra task B
- **Kind:** technical
- **Question or problem:** Every change of a text, a configuration file, a guide or the specification needs a chain of new check sums. Until now it was a set of scratch scripts outside the repository, and plans 19 and 22 need it again.
- **Options:** describe the scripts once more; make one tool of them
- **Chosen:** one tool, `tools/asset-pipeline/content-chain.cjs`, with a self-test in `basic.repository`. It writes the pages of the fields too, also those that had no generator. The bindings stay a step of their own, because they want a clean tree and an own commit.
- **Follow-up:** none

## U-115: Item names come from the text catalog only

- **Step:** execute 09-19, task 1
- **Kind:** design
- **Question or problem:** The inventory took the names of items from the field `name` in `items.json`. The catalog has the same names since 09-18, so one of the two places is no longer shown.
- **Options:** (a) keep the field as the source and do not translate names; (b) take the catalog and leave the field in the file with an honest note; (c) remove the field from `items.json`.
- **Chosen:** (b). A name must be translatable. Removing the field would change the format of a file that players edit and that saves carry.
- **Follow-up:** The field page says that no screen of a run shows this name.

## U-116: "Holds nothing" is a value and not a row of its own

- **Step:** execute 09-19, task 1
- **Kind:** technical
- **Question or problem:** The catalog had one row for "Holds nothing" and one for "Holds {shown}". The details show the words left and the value right, and nothing in the first row says where the value begins. The row "{shown} kg" was used by no code, because the row of the weight has the unit itself.
- **Options:** (a) split the text at a space, which breaks in other languages; (b) rename the first row to the value "nothing"; (c) show "Holds nothing" without a value on the right.
- **Chosen:** (b), and the unused row is gone. The text on the screen is the same as before. The catalog has one row less (839 instead of 840 required rows).
- **Follow-up:** none

## U-117: The list of players stays below the run menu

- **Step:** execute 09-19, task 2
- **Kind:** design
- **Question or problem:** The clock and the sign of the alarm now lie in front of the open run menu. The research of the client wanted the same for the list of players.
- **Options:** raise the list too; leave it below the cover of the menu
- **Chosen:** it stays below. In front it would hide a part of the page Controls, and a host that does not answer has a notice above the menu already.
- **Follow-up:** 09-22 looks at the open menu with a warning clock and the sign of the alarm

## U-118: Health and stamina are cut down to whole points

- **Step:** execute 09-19, task 3
- **Kind:** design
- **Question or problem:** Point 3 of issue 53 wants whole numbers and no 0 for somebody who still lives. A number can be rounded or cut.
- **Options:** round to the nearest; round up; cut down with 1 as the least of the living
- **Chosen:** cut down, and a rest below one point shows 1. Then 100 always means full, and 0 always means dead or empty. The bar keeps the exact share. The health of buildings keeps its decimals, because work repairs it in parts of a point.
- **Follow-up:** none

## U-119: The buttons of the camp window lose the tooltip that repeats them

- **Step:** execute 09-19, task 3
- **Kind:** bug
- **Question or problem:** Point 6 of issue 53 names a price that the player cannot pay in the camp window. The plan listed the common button, but these order buttons set a tooltip of their own: the text of the button and the reason below it. Without them the point would stay open.
- **Options:** change only the places of the plan; change the order buttons too; remove every tooltip of the camp window
- **Chosen:** the second one. The orders of the main building and of a site, the bell, Recruit, Sell, the tabs and the food rows have no tooltip any more. The reason stands below the button, and a screen reader gets it as the description. The bench, the jobs, the people and the amounts of food keep theirs.
- **Follow-up:** 09-22 looks at a disabled price in the camp window

## U-120: Issue 53 stays open with point 4 only

- **Step:** execute 09-19, task 3
- **Kind:** scope
- **Question or problem:** Five of the six points are done with 09-18 and 09-19. Point 4 is the deer with a partly transparent body in the picture `deer_look_0`.
- **Options:** change the picture here; close the issue and open a new one; leave the issue open for this point
- **Chosen:** leave it open. It is a change of art and not of these screens.
- **Follow-up:** 09-23 writes a comment that names only point 4

## U-121: The overflow rows of the hub check the end of the long line, not its text

- **Step:** execute 09-20, task 2
- **Kind:** design
- **Question or problem:** The plan compares the page of the state `overflow` with 2,048 times `x`. The page puts the documentation of all fields before these letters. With the content of today it has 2,230,063 bytes, and the debugger sends a value of at most 1 MiB. The text cannot be read in the window.
- **Options:** change the page of the hub; leave the text unchecked; check what only the long line can cause
- **Chosen:** the last one. The self-test finds the 2,048 letters in the source of the page. In the window, wrapping is off, and Ctrl and End must move the view at least 8,192 pixels to the right (4 for each letter). Only the end of a line of this length does that. The number is kept in the record of the row.
- **Follow-up:** 09-23 sees the row in a window for the first time

## U-122: The reader of the debugger packets takes a text up to the size of a packet

- **Step:** execute 09-20, task 3
- **Kind:** fix in a tool
- **Question or problem:** `native-observer.cjs` ended the session with `DEBUG_STRING_LIMIT` at a text of more than 65,536 bytes. The pages `TXT-01` and `TXT-02` show the whole catalog with 887,463 and 973,945 bytes. A packet may have 1 MiB.
- **Options:** make the pages of the hub shorter; leave their text unchecked; take the limit of the packet for a text too
- **Chosen:** the last one. The packet limit still holds, so nothing larger comes in than before. A self-test reads a text of the largest allowed size and refuses one byte more.
- **Follow-up:** the largest packet of `TXT-02` has 990,192 bytes. About 58 KB are left until the limit. The self-test `LongTexts_OfTheTextPages_FitOnePacketOfTheDebugger` turns red before a window run does. The file is an input of 18 older hub rows, so 09-23 may have to run them again

## U-123: The step of H26 reads the status line of the sound page itself

- **Step:** execute 09-20, task 3
- **Kind:** design
- **Question or problem:** The plan compares a part of the line `Status` in a checkpoint. The line holds the running time. A checkpoint needs two equal looks at the whole value, so it never settles.
- **Options:** leave the line out; change the page; read the line in the step
- **Chosen:** the last one. The step waits for `Muted · Sound muted` and the full warning in one look, keeps the line in the record, and fails without it. The checkpoint compares the loops and the switch.
- **Follow-up:** none

## U-124: Every test method has a row, and a check says so

- **Step:** execute 09-20, extra task A
- **Kind:** test selection
- **Question or problem:** 40 test methods of eight classes were run by no active row. Six of them are the edge tests E027 to E031 and E049 of this phase. Two more methods of `ContentInspectorTests` were missing in the list of the rows `hub.source` and `hub.lifecycle`, so these two rows could not pass.
- **Options:** give all of them the tier 1; give each its place by what it does
- **Chosen:** the second one. 36 methods open no socket and start no process, so `basic.pure` runs them. The four that build a copied project are cases of the verification group `rules`. The list of the hub rows names the two methods. Tests that a row already ran stay as they are.
- **Follow-up:** `basic.repository` fails with `TEST_WITHOUT_ROW` and the names when a new test has no row. The floor of the group `rules` is 369 now

## U-125: Six runs of the map IDs instead of thirty-six

- **Step:** execute 09-20, extra task B
- **Kind:** test time
- **Question or problem:** `basic.pure` came near its limit of 360 s. `MapIdTests` was the slowest class with 23.8 s. It played one run for each pair of six places and six names. The task also names the eight tests of `DocumentationProjectTests`, but none of them has a tier. `basic.pure` does not run them, and the verification runner starts a process for each, so one shared evaluation saves nothing there.
- **Options:** play fewer pairs; give one run six pairs; share the start of a run between tests
- **Chosen:** the second one. Each run renames all six places, and over six runs each place gets each name, so all 36 pairs are still played and loaded. The class takes 7.4 s. Preparing a run takes 4 to 30 ms, so a shared start saves little. The other nine slowest classes spend their time on the play or on the measurement itself and stay as they are.
- **Follow-up:** none

## U-126: A long profile name widens its list in the main menu

- **Step:** execute 09-21, task 2
- **Kind:** game bug, repaired in its own commit
- **Question or problem:** Rendered check 1 wants a name of 40 Chinese characters whole in the main menu. The list of the profiles is 640 px wide and cut the name without a sign.
- **Options:** a smaller font; two lines in the list; a wider list for a long name
- **Chosen:** the last one. The list grows on both sides, up to 1,200 px. A short name keeps the 640 px of the other fields, so the menu looks as before.
- **Follow-up:** the first window run must show that the wide list looks right. The heading of the inventory still cuts such a name with an ellipsis and a tooltip, as its own rule says

## U-127: The window row dismisses a failed save, not a good one

- **Step:** execute 09-21, task 2
- **Kind:** contradiction in the plan
- **Question or problem:** The plan dismisses the notice "saved" with a click. The UI contract and the game give the button Dismiss only to a save that failed. The in-run menu also takes such a notice away when it closes.
- **Options:** add Dismiss to every notice; leave the click out; make a save fail while the menu is closed
- **Chosen:** the last one. The row holds the save at the stop `whole`, closes the menu, puts a file in the place of the save folder and lets the save go on. The notice shows with Dismiss, and one click takes it away. The picture of the good save is taken too.
- **Follow-up:** none

## U-128: The screens make room for longer words

- **Step:** execute 09-21, task 3
- **Kind:** game bugs, repaired in their own commit
- **Question or problem:** The walk with the longer texts found faults that the UI contract forbids. The name of a new run stopped the game when the words of the catalog alone have more than 40 characters, so no run could start. Buttons of the main menu, of Load, of the run settings and of the LAN list were cut or lay over each other. The world hint was cut, because its label got a short text first and the whole one later in the same frame. The victory card went below the view under a high hint. The button that closes the inventory or the camp lay under the load meter
- **Options:** leave the faults for a later phase; judge only the delivered texts; repair the screens
- **Chosen:** repair them. A start screen wraps the texts of its buttons and gives them more height. The default name ends early when it is too long. A card that would leave the view goes up again over the hint. In the camp window, the inventory and the site panel a text that has no room ends with an ellipsis and has the whole text as its tooltip. With the delivered texts only the Load screen changes: when a long run name needs a second line in its heading, the list starts 37 px lower instead of 28 px, and a third line is allowed (corrected in 09-22)
- **Follow-up:** the rows of the camp and inventory panels do not grow for a language with longer words. Decide that when a second language comes. The first window run must look at the menus with the longer texts

## U-129: The walk has its own files, and its own rule for an ellipsis

- **Step:** execute 09-21, task 3
- **Kind:** detail that the plan leaves open
- **Question or problem:** The plan puts the table of the surfaces into `persistence-window.cjs`. The table needs the drivers of the camp and of the campaign, and the judges must stay free of them. The older panels cut a title with an ellipsis, as their contracts say, and the judge `whole` refused that
- **Options:** one large file; three files. For the ellipsis: leave the older panels out of the walk, or let the record say that a cut text ends with an ellipsis
- **Chosen:** `persistence-steps.cjs` has the actions of a player, `persistence-surfaces.cjs` has the table and the walk, and `persistence-window.cjs` has the judges. The record has the new value `shortened`. `whole` accepts it only in the camp window, the inventory, the site panel and the HUD. The survivor dies by the club and not by arrows, because the stand-in needs its arrows for the main building. Behind the victory card only the button of the inventory counts, because the card covers a part of it by design
- **Follow-up:** none

## U-130: One window row runs at 1920x1080

- **Step:** execute 09-21, task 4
- **Kind:** exception from a rule of the workflow
- **Question or problem:** `docs/workflow/local-testing.md` says that every routine local window is 1280x720. The interface contract asks for each screen at 1280x720 and at 1920x1080
- **Options:** judge the large size only by eye in 09-22; run every window row at both sizes; run one row at the large size
- **Chosen:** the last one. `persistence.solo.surfaces-large` walks over all screens in a window of 1920x1080 that is alone on the desktop. All other rows keep 1280x720. The game counts in 1280x720 at both sizes, so the same judges work
- **Follow-up:** 09-22 checks in its first window run that the picture really has 1920x1080 pixels on this desktop

## U-131: Cancel is pressed on a join that nobody answers

- **Step:** execute 09-21, task 4
- **Kind:** the plan cannot be done as written
- **Question or problem:** The plan cancels the join to the real host once. On one computer that join takes about 0.4 s, so a physical click on Cancel would sometimes be too late, and then the row would fail without a fault of the game
- **Options:** try the click and repeat it; hold the host with a new test action; join a place that never answers
- **Chosen:** the last one. The driver hears what the host tells the network and repeats it with the port of a silent place. So the list has a run with the same long name, the loading screen stands with this name, and Cancel has time. Then the guest joins the real run, and its steps are judged from the draw record. The host with other content ends before that, because three rows with long names do not fit into the list
- **Follow-up:** none

## U-132: Names and small steps of the LAN window rows

- **Step:** execute 09-21, task 4
- **Kind:** details that the plan leaves open
- **Question or problem:** `persistence-lan.cjs` was the name of the helpers of the headless rows, and the plan gives this name to the new driver. The draw record had no text of a name label. The in-run menu has seven entries and not six, because Picture came later. A run for four has no free place for a player without a window
- **Options:** another name for the driver, or another one for the helpers. For the label: only its place, or also its text
- **Chosen:** the helpers are now `persistence-guests.cjs`. The record of an actor has the new value `nameText`. The row compares the seven entries by their names. In the form for four players `guest-2` is the guest whose process is killed. In `persistence.lan.loss` the two hits come one after the other, each behind the inventory of the player who is hit, because one stand-in cannot hit the player who stands behind the other. Both kills have the case ID `persistence.lan.loss`
- **Follow-up:** none

## U-133: The packaged row waits for the output of its probe

- **Step:** execute 09-22, task 2
- **Kind:** failure, a test was wrong
- **Question or problem:** The first real run of `survivors.packaged` was red with "one exit save after each leave". Run `72453a52-f796-4ff1-bfd6-8807ebf7c399` has the proof that the game was right: `normal/console.log` has both lines, `["00000001-exit.kzsave"]` and `["00000002-exit.kzsave"]`, and the second save lies in the folder of the run. The driver waited only for the frame record of the menu. The probe looks for the saves one frame later, so its second line came after the comparison
- **Options:** wait a fixed time; let the wait ask for the menu and for the second line
- **Chosen:** the second one. The limit of the wait and the expected names stay the same. A line that is not whole yet does not count. `PackagedProbe_SecondLeave_NeedsTheMenuAndBothLines` covers it
- **Follow-up:** none

## U-134: The two text tables may have 4096 rows in the pack reader

- **Step:** execute 09-22, task 2
- **Kind:** bug of this phase
- **Question or problem:** The reader of the content pack allows 1024 records in one list. The phase brought the texts from 722 to 1211 rows. So the reader refused `en.json` and `expanded.json`, and with them seven outputs: DT-18, DT-19, DT-24, DT-26, DT-27, TXT-01 and TXT-02. The inspection hub showed 173 of 180, also in an exported build. The players saw all texts, because the game reads them another way. No unit test loaded the delivered pack, so only the content rows found it
- **Options:** split each table into two files; raise the bound for every list; give the two text tables a higher bound of their own
- **Chosen:** the last one, 4096 rows. The bound of all other files stays 1024, and the bound of 1 MiB for each file stays too. A split would change the index, the authoring tools and every reader. `DeliveredPackTests` now loads the delivered pack in `basic.pure` and expects all 180 outputs
- **Follow-up:** none. The larger table has 952,261 of 1,048,576 bytes, so the size is the next bound

## U-135: The rule of a walking wave counts a blow after the last audit row

- **Step:** execute 09-22, task 2
- **Kind:** failure, a test was wrong
- **Question or problem:** `campaign.headless.nights` was red in run `87c79568-dec1-4c45-9c0c-0dd70036c0c3` with "zombie-000029 moved from -50794.5 to -47780 in 545 ms, pushed 0". The game was right. The record of the game has one step of 511 ms. In it the defenders and the runner walked past each other, and the defenders hit it from behind. The record at -47780 shows the hit at 1579640 with a push of 1.6 u and the hit number 2. The zombie died 16 ms later. The audit writes a row only now and then, so its last row of this zombie was from before the hit. The rule came with pull request 64 and took "no hit" for the time after the last audit row
- **Options:** run the row again until no zombie dies in such a moment; make the steps of the test smaller; take the number of hits from the public record for this one point
- **Chosen:** the last one. The number of hits in the public record is the same counter as in the audit. Each hit explains a push of 2 u at most, as before. Without a hit in the record the rule is as strict as before. Between two audit rows nothing changed. `WaveWalks_BlowAfterTheLastRow_CountsByItsPublicNumber` has the real numbers and four cases that stay forbidden
- **Follow-up:** none. That fighters walk past each other in a long step is known (U-109)

## U-136: A save above a size limit of this release is from another release

- **Step:** execute 09-22, task 3, round 1, part A (1-05)
- **Kind:** decision of the orchestrator, a tested rule changes
- **Question or problem:** `saves.md` says that the limits only rise. A later release can so write a file, a header or a content that is larger than this release allows. This release called such a save damaged, and a damaged exit save goes with the next exit
- **Options:** leave it and give a higher limit another folder later; name the reason "another release"
- **Chosen:** the second one, now, because this release is the one that meets the later files. The header is read first. When it is whole and names a size above a limit, or is itself above 65,536 bytes, the reason is `Release`. Its facts show, and the exit rule treats it like any other save of another release. A large file without a whole header stays damaged. `format` and `compatibility` keep the number 1
- **Follow-up:** none. Two values left the list of wrong header fields in `Check_HeaderFieldOutsideItsLimit_IsChanged`, the packed size and the content one byte above the limit. `Check_AboveALimit_IsAnotherRelease` tests them with the new reason

## U-137: A temporary file of a save stays for ten minutes, and a held file is tried again for one second

- **Step:** execute 09-22, task 3, round 1, part A (1-24 to 1-27, hand-off A-09 and A-11)
- **Kind:** detail that the plan leaves open
- **Question or problem:** Two games can save the same run. The second one deleted the temporary file of the first. A virus scanner can hold a new file for a moment. A run whose first save was killed left a folder that no list shows
- **Options:** a lock file for each run; an age for temporary files. For the scanner: fail at once, or try again
- **Chosen:** an age of ten minutes, counted from the time of the save. A clock that is wrong in the other direction counts in the same way. The next save of any run removes older ones, and with them the folder of a run that has nothing else. For the scanner ten tries in about one second, only on Windows and only for "in use" and "access denied". The worker waits, never the picture
- **Follow-up:** none

## U-138: A world whose steps fail for two seconds tells it in a notice

- **Step:** execute 09-22, task 3, round 1, part A (1-20)
- **Kind:** decision of the orchestrator, a new text
- **Question or problem:** When each step of the world failed, the picture stood still and no text said why. Save, Leave and Quit worked, but the player had no reason to use them. U-67 said that no text is needed
- **Options:** leave it as it was; close the run by itself; tell it and let the player choose
- **Chosen:** the last one. After two seconds without a good step the host reads the notice "The world has stopped. Load an earlier save." It stays until a step works or the run is left. The menu of the run still opens and leads to the main menu. A single failure stays silent, because the next step mostly works. Guests read that the host does not answer, as before. The older saves stay: the exit save of such a run has its own places
- **Follow-up:** none. `NoticeKind` has one more value, so the list of names in `DestroyedPortal_GivesNoMessage` has it too. The catalog has 1212 rows

## U-139: The list of players shows the limit of the run

- **Step:** execute 09-22, task 3, round 1, part A (1-63 and 1-72)
- **Kind:** bug of this phase
- **Question or problem:** The two headings of the list said "/4 players" as fixed text. Since this phase the limit is a setting from 1 to 4
- **Options:** drop the limit from the text; pass it in
- **Chosen:** the second one. The rows have the whole number `{limit}`. A guest uses the rules that the host sent
- **Follow-up:** none. The two rows of `PlayerCopyTable` now have the limits 3 and 2

## U-140: The view of a guest stands still in a wide window while the host is silent

- **Step:** execute 09-22, task 3, round 1, part A (1-51)
- **Kind:** decision of the orchestrator, a bug that is older than the phase
- **Question or problem:** In a view wider than 16:9 the held picture moved by 40 px or more in each frame, because its place was read with the real width and written with the fixed one. The fault is older than phase 9. But losing the host is a rule of this phase
- **Options:** an issue for later; repair it now
- **Chosen:** the second one. The place is read back in the same way as it is written. `ScreenRegression.HeldView` proves it in the engine with a view of 1359 px
- **Follow-up:** none

## U-141: A save holds that the last strike of a hand was a heavy blow

- **Step:** execute 09-22, task 3, round 1, part A (1-12)
- **Kind:** decision of the orchestrator, a new required field
- **Question or problem:** The save had the start, the wait and the weapon of the last strike of each hand, but not that it was a heavy one. After a load a strike of the other hand could join it within 50 ms, which no heavy blow allows
- **Options:** say in a comment that a save does not hold it; save it
- **Chosen:** the second one: `Heavy` in `LeftStrike` and `RightStrike`, required like the other fields. `format`, `compatibility` and the version of the run part stay 1, 1 and 3, because no save has been given to a player yet
- **Follow-up:** none. After the first release such a field needs a step

## U-142: The used up draws for a survivor stop no save

- **Step:** execute 09-22, task 3, round 1, part A (1-01)
- **Kind:** bug of this phase, a tested rule changes
- **Question or problem:** A run draws a survivor for a guest who comes. From the end of the 1,000,000 draws on it takes the first free one, so the run goes on. But the check of a save refused a number above the half, so every save of such a run failed
- **Options:** take the first survivor from the half on; drop this one row of the check
- **Chosen:** the second one. The end of this counter stops no step, and the number itself is still limited. The case with 500,000 left `CounterWithRoom_LoadsAndGoesOn`. `Draws_UsedUpByGuests_KeepEverySave` tests the values around the half and at the end
- **Follow-up:** none

## U-143: Old item answers are compared with the largest grid

- **Step:** execute 09-22, task 3, round 1, part A (1-03, hand-off A-07)
- **Kind:** detail that the plan leaves open
- **Question or problem:** The last answer to a player names the changed cells of the stash. After a later step with a smaller grid such a cell would lie outside, and each save would fail until the next action of this player
- **Options:** a rule in `saves.md` for the author of the step; a check that does not depend on the present grid
- **Chosen:** the second one. The cells must lie inside of 64 by 64, the largest grid of the reader. It cannot happen with format 1, but it costs two words now
- **Follow-up:** none

## U-144: A disk that hangs keeps the player waiting

- **Step:** execute 09-22, task 3, round 1, part A (1-15 and 1-21, hand-off A-06)
- **Kind:** decision of the orchestrator
- **Question or problem:** When a call to the disk never returns, the exit save never ends. The player waits at "Saving the run…", at the defeat screen or at Quit
- **Options:** give up after about 20 s and offer to leave without saving; no new way out in this phase
- **Chosen:** the second one. The UI contract allows the wait. Mostly the system gives an error after a while, and then the known choices come. To leave earlier would lose the run
- **Follow-up:** none in this phase. A later phase can add the choice when a player reports such a disk

## U-145: The host ignores a confirmation of a state that it never sent

- **Step:** execute 09-22, task 3, round 1, part A (1-34, 1-35, 1-40 and 1-41, hand-off B-12)
- **Kind:** decision of the orchestrator
- **Question or problem:** A changed guest can confirm a revision from the future and so stop the parts that it still needs. It can also send greetings without end
- **Options:** a limit for messages of each guest; only refuse what cannot be true
- **Chosen:** the second one. A confirmation above the newest revision of the host changes nothing. A flood limit is not part of this phase: the game is for a LAN of people who trust each other, and one update reads at most 64 messages
- **Follow-up:** none

## U-146: A session that ended stays in the list for up to 3.5 s

- **Step:** execute 09-22, task 3, round 1, part A (1-36, hand-off B-15)
- **Kind:** limit of this version
- **Question or problem:** A host that leaves only stops its adverts. The others see its row until nothing was heard for 3.5 s
- **Options:** a last datagram "gone"; name it as a limit
- **Chosen:** the second one, in `boundaries.md`. The datagram needs a new word that older games do not know, it can get lost, and then the 3.5 s are needed anyway. Nobody loses anything
- **Follow-up:** none

## U-147: A goodbye that meets a long frame of the host can get lost

- **Step:** execute 09-22, task 3, round 1, part A (1-43)
- **Kind:** a finding that the code cannot repair where it was named
- **Question or problem:** When the goodbye and the end of the connection wait together for a frame of the host, the goodbye is lost, and the survivor waits up to 10 s for its work. The finding said that the connection service throws the packet away
- **Options:** keep the number of the peer until its last packets were read; a goodbye with an answer; no change
- **Chosen:** the last one. The first one was built and tried with two real connections: the host read 0 packets, so the network library itself drops what it has not given out when the connection ends. An answer to the goodbye is a new message and a new protocol. The leaving guest already waits 250 ms, and the time limit is the second way
- **Follow-up:** none

## U-148: Long texts end with an ellipsis, and the hint gives way

- **Step:** execute 09-22, task 3, round 1, part B (1-116)
- **Kind:** a fault of this phase in the game, and tests that change
- **Question or problem:** The texts of the HUD and of the inventory came into the catalog in plans 09-18 and 09-19, so `expanded.json` makes them long too. The names of keys and targets stand inside of other texts, so the hint has the label of the inspection up to eight times and gets 360 to 625 px high. The action row, the tiles, the quick label and the notes of a pane passed their places, and the prompt of a rally lay over the action row
- **Options:** shorter long texts; a judge that ignores the HUD; repair the places
- **Chosen:** the last one. The texts of the tiles and buttons end with an ellipsis. The hint hides while the prompt or the victory card does not fit below it, because the offer and the buttons matter more. With our own texts this never happens. The judge accepts an ellipsis only on a long text of the inspection and only in the inventory, the camp window, the site panel and the HUD. `campaign.solo.expanded` takes its picture of the hint between the wall and the trees, and `persistence.solo.surfaces` takes it beside the rally point, because the hint shows nowhere else in full. The target list of that row opens at the barracks
- **Follow-up:** none

## U-149: Time limits after new measured times

- **Step:** execute 09-22, task 3, round 1, part B (1-121, T-03)
- **Kind:** test
- **Question or problem:** T-03 says that 110 s for `campaign.headless.lan.orders` is above the rule. `persistence.headless.lan.compatibility` needed 51.4 of 60 s on a busy disk, and `camp.headless.main-tiers` 44.1 of 60 s
- **Options:** 101.5 s for the first row; no change; the rule as it is written
- **Chosen:** the last one. `08-SCENARIOS.md` and `09-SCENARIOS.md` say: 1.4 times the slowest pass, rounded up to 10 s. For 72.5 s this is 110 s, so T-03 is no fault. New passes of the same row needed 24.3, 25.4 and 36.6 s. For 51.4 s the rule gives 80 s, and for 44.1 s it gives 70 s. No check of a row changed
- **Follow-up:** none

## U-150: How long a test may keep the host silent

- **Step:** execute 09-22, task 3, round 1, part B (1-117, 1-119, 1-123)
- **Kind:** test
- **Question or problem:** A guest counts as cut off after 2 s without a word of the host, and it gives up after 10 s. Some drivers held the network for 6 s, waited 12 s for the menu, or allowed a silence for the rest of the row
- **Options:** a longer limit in the game for tests; times that fit the rules of the game
- **Chosen:** the last one. The held road is 1.9 s, and a self-test compares it with the limit in the code. The list of the guest is open before the hold. A wait for the menu after a lost host is 20 s. An expected silence begins when the row stops the host and ends when it is back. Each silence outside of it fails the row, for every guest of the group
- **Follow-up:** none

## U-151: The picture runner waits up to 5 s after Leave

- **Step:** execute 09-22, task 3, round 1, part B (T-05)
- **Kind:** test
- **Question or problem:** The exit save comes before the menu (U-15), so the first picture after Leave can still show the run. The wait had no entry
- **Options:** one picture, as before; a wait with a limit
- **Chosen:** the last one. 232 exit saves in kept runs without a window kept the run open for 22 ms in the middle and 1,111 ms at most, and 14 in dry runs for 582 ms at most. All callers of `leaveRun` check afterwards that no actor shows, so a run that stays open still fails
- **Follow-up:** none

## U-152: One hit explains one push, also after the last audit row

- **Step:** execute 09-22, task 3, round 1, part B (U-135)
- **Kind:** test
- **Question or problem:** After the last audit row each point of a zombie got the whole range of its hits, 2 u to both sides for each hit. For one point this is a bound. Between two such points the same hit counted twice, so a zombie could jump 4 u there and back without a new hit
- **Options:** keep it; count only new hits between two points
- **Chosen:** the last one. `WaveWalks_BlowAfterTheLastRow_CountsByItsPublicNumber` has the case. It was red with the old rule
- **Follow-up:** none

## U-153: The number of required texts is 840

- **Step:** execute 09-22, task 3, round 1, part B (final checks)
- **Kind:** test
- **Question or problem:** `Parse_PackagedCatalog_ServesEveryCampRow` expects 839 required texts and got 840. It has failed since `84325214` of part A, because no full run came after that commit
- **Options:** take the text out again; correct the number
- **Chosen:** the second. `84325214` added `notice.world-stopped`, the notice for a world that stands still, and the game shows it. No other text was added. The comparison of all `camp.` texts in the same test did not change
- **Follow-up:** none

## U-154: The run remembers a survivor when its player gets a new connection, and never for a guest that still loads

- **Step:** execute 09-22, task 3, round 2
- **Kind:** design
- **Question or problem:** Since the repair of 1-44 a player whose replacement ended before it was ready was forgotten (2-01, 2-11). A save that was made during a join held the survivor of this visit, but the live run kept the older one (2-02, 2-12)
- **Options:** write the link again for each guest that leaves; write it at the replacement and take only guests who play into a save
- **Chosen:** the second. One rule holds in the live run and in a save: a player who never came into the run controlled nobody. The link of a player who played is written in the step that moves its survivor. The form of the save does not change
- **Follow-up:** none

## U-155: Only the host reads that the world has stopped, and it is judged by the whole update of the run

- **Step:** execute 09-22, task 3, round 2
- **Kind:** design
- **Question or problem:** A guest whose own update fails in each frame read "Load an earlier save.", but it has no save (2-06, 2-18). On a host the notice also shows when the world goes on and only the work after it fails in each frame. U-138 speaks of the steps of the world
- **Options:** compare the time of the world before and after each update too; show it to the host only and keep the judgement
- **Chosen:** the second. After such an error the screens and the guests get nothing new, so the advice is right for a host in both cases. A guest reads that the host does not answer when it does not. This replaces the word "step" of U-138, and the sentence "No new text is needed" of U-67 ended with U-138. The UI contract has the notice now, between the silent host and a failed save
- **Follow-up:** none

## U-156: The second press of a double click that ended a run reaches nothing in the main menu

- **Step:** execute 09-22, task 3, round 2
- **Kind:** design
- **Question or problem:** The main menu shows at once after Leave, and its Quit can lie below the button of the page Leave. A double click then closed the game (2-04)
- **Options:** ignore the mouse for 500 ms after the arrival; ignore only a press that the system calls the second one of a double click; leave it
- **Chosen:** the second. It needs no clock and no rule in a screen: the engine marks such a press. The first press that is no second one ends the rule, so no later double click is lost. The run is saved in both cases
- **Follow-up:** none

## U-157: Two launches of the packaged game are told apart by their times, not by their process numbers

- **Step:** execute 09-22, task 3, round 2
- **Kind:** a test that was wrong, decided by the orchestrator
- **Question or problem:** `export.portability` failed in run `e92c2435` because Windows gave the second launch the process number of the first one. Nothing was wrong with the package (2-17)
- **Options:** run the row again; compare the time when each process began; compare the times that the tool writes for each launch
- **Chosen:** the last one. The first launch must have ended before the second one began, so they are two processes. The same rule stands in the check of the receipt, which now has both times of each launch. A receipt that names one launch twice is still refused. The unit test has the same process number twice, and it was seen red with the old rule
- **Follow-up:** none

## U-158: The specification gives the right reason for a lost heavy blow

- **Step:** execute 09-22, task 3, round 2
- **Kind:** a correction of a text, decided by the orchestrator
- **Question or problem:** Section 17.16 said that a load loses a heavy blow in the air "because the load ends the control of the player". The game does not do that: the survivor stays in the control of its player (2-30)
- **Options:** leave the sentence; correct the reason; let a heavy blow go on after a load
- **Chosen:** correct the reason: nobody holds the button any more after a load. The rule is the same, so no test of a rule changes. The copy in `fields-session.json` and all stored checksums are renewed
- **Follow-up:** none

## U-159: The second press of a double click counts only while the same screen still shows

- **Step:** execute 09-22, task 3, round 3
- **Kind:** design
- **Question or problem:** U-156 covered only the way to the main menu. After a failed exit save the second press chose "Leave without saving" or another button of the page (3-01), and after a defeat it changed a value of the new run (3-02). A double click on "New solo run" changed a value too, and one on the victory card left the run without the question
- **Options:** repeat the rule of U-156 at each of these places; one rule for every change of the screen; ignore the mouse for some time after a change
- **Chosen:** one rule. The screen, the page of the menu and whether a panel covers the world are compared in each frame. When one of them changed after the first press, the second press reaches nothing. A press that the system does not call a second one always counts, so no single click is lost, and there is no clock. This replaces the rule of U-156. The class `ScreenClick` holds it, so `RunExit` lost its own part. The unit test of U-156 moved to `ScreenClickTests` with more cases
- **Follow-up:** none

## U-160: No check may ask for a new process number after a process has ended

- **Step:** execute 09-22, task 3, round 3
- **Kind:** a rule that was wrong, decided by the orchestrator. It follows up U-157
- **Question or problem:** Three more checks took a new process number as the proof of a second process: `survivors-packaged.cjs`, `network.cjs` and `lan-checks/scenarios.cjs` (3-04). Windows may give the number of an ended process again. The check of the evidence behind two of them had the same rule, so a repair of the three places alone would only have moved the failure
- **Options:** drop the comparisons; compare the time when each process began with the time when the one before ended
- **Chosen:** the times. Each launch writes the time before it starts, and the end of each process was written already. One after another means that each one ended before the next began. In the evidence, two processes with one number are accepted only when these times prove the same. Processes that run at the same time keep the comparison of their numbers, which is right there
- **Follow-up:** none

## U-161: The unused check of a portable receipt is removed

- **Step:** execute 09-22, task 3, round 3
- **Kind:** dead code
- **Question or problem:** Nothing calls `validatePortableReceipt` in `export.cjs` (3-05). A check could have got lost
- **Options:** call it again; remove it
- **Chosen:** remove it. No check got lost. Commit `c993ea07` of the quick task 261218-h68 removed its callers on purpose, together with the asset runner that was tied to one commit, and left this function behind. No test used it. `export.portability` makes and checks the two launches itself, with `launchedApart`. U-157 names "the check of the receipt". That was this function, so that sentence has no object any more
- **Follow-up:** none

## U-162: The choices after a failed exit save take no press of the mouse for half a second

- **Step:** execute 09-22, task 3, round 4
- **Kind:** design. It extends U-159
- **Question or problem:** The system calls the third press of quick clicks a first one again, so it always counted. After a failed exit save it could choose "Leave without saving" (4-01). A click out of impatience while "Saving" shows can do the same
- **Options:** swallow each press that comes within 500 ms after a swallowed one, on every screen (the first idea of the orchestrator); let only this page wait for 500 ms after it shows, as the review proposed; accept it
- **Chosen:** the second. It is smaller and safer than the first. The first one would go on for as long as the player clicks quickly, so after a panel closed it could swallow every quick blow of a fight. It would also miss the click out of impatience, because the press before that one counted. This page is the only place where a wrong click can lose the run. The defeat screen waits for the same 500 ms. On every other screen a press that is no second one still counts at once. The keyboard does not wait, because the focus starts on "Retry save". The caller gives the time, so `ScreenClick` still has no clock
- **Follow-up:** two rows with a window click "Return to play" on this page. They wait for the half second now. They run in 09-23

## U-163: A key or the network between two clicks can take the second click, and this is accepted

- **Step:** execute 09-22, task 3, round 4
- **Kind:** an accepted case. It makes U-159 exact
- **Question or problem:** U-159 says that no single click is lost. When a key opens or closes a panel between two quick clicks at one place, the system calls the second click the second press of a double click, and it reaches nothing (4-02). In a fight this costs one blow. The same happens when the network closes a panel
- **Options:** let a key press that changes the screen clear the mark; accept it
- **Chosen:** accept it. It needs two clicks at the same place within the double click time and a key between them, and it costs one click. The next click counts at once. To clear the mark, the game would have to know whether the key or the click before it brought the screen. A wrong answer opens the way to the faults 3-01 and 3-02 again, and those cost more. The comment of `ScreenClick` names the case now
- **Follow-up:** none

## U-164: English sentences run from left to right, also with an Arabic name in front

- **Step:** execute 09-22, task 4, pictures
- **Kind:** design
- **Question or problem:** The engine takes the direction of a line from its first letter. "{name} joined" with an Arabic name showed the words in the wrong order
- **Options:** put invisible marks around each name; give the texts that can begin with a name a fixed direction; accept it
- **Chosen:** the second. The game has only English texts. Marks would also stand in the texts that the tests and the picture records read. Fields for typing keep the direction of their text, so an Arabic name is typed as usual
- **Follow-up:** a translation into a language from right to left would need this again

## U-165: The list of targets shows no sign for more than five rows

- **Step:** execute 09-22, task 4, pictures
- **Kind:** an accepted case
- **Question or problem:** With eight things in reach the list shows five rows. Nothing in it says that more follow
- **Options:** add a scroll bar or a line; leave it
- **Chosen:** leave it. The UI contract fixes the look and says only that the list scrolls. The hint names the number. For the picture the private copy had a wider reach of the building places than the game
- **Follow-up:** the creator can ask for a sign when he looks at small-9-seven.png

## U-166: With four players the head line of the player list gives way to an open map or panel

- **Step:** execute 09-22, task 4, pictures
- **Kind:** design
- **Question or problem:** The list of players has a head line and one line for each player. With four players it reaches below the top edge of the map and of the panel of a building, so these covered the fourth name
- **Options:** move the map and the panel down; make the lines of the list smaller; hide the head line while a map or a panel is open and the names would not fit; accept it
- **Chosen:** the third. The map and the panel have no free room, and smaller lines would be hard to read. The head line holds only the connection and the number of players, and it comes back when the map or the panel closes. With up to three players nothing changes
- **Follow-up:** none

## U-167: The rally prompt and the victory card give way to the open list of targets

- **Step:** execute 09-22, task 4, pictures
- **Kind:** design
- **Question or problem:** With long texts the list of targets grew over the values at the top left, and the rally prompt or the victory card lay under it
- **Options:** make the list narrower; move the prompt; limit the height of the list and hide what it would cover; accept it
- **Chosen:** the third. The list is at most 388 pixels high and scrolls. The prompt and the card hide only while the open list would cover them, and they come back when it closes
- **Follow-up:** none

## U-168: Texts that are too long for a fixed box end with an ellipsis

- **Step:** execute 09-22, task 4, pictures
- **Kind:** design
- **Question or problem:** The longer texts left their boxes in the HUD, the inventory, the camp window and on small buttons
- **Options:** make the boxes grow; use smaller letters; wrap where there is room and end the text with an ellipsis elsewhere
- **Chosen:** the third. The buttons of the run menu wrap. The values of the HUD, the headings of the inventory, the tabs of the camp and the signs on small buttons are cut. The limits are meant for longer texts only. Whether each English text looks as before is still to be compared in the sets small and large
- **Follow-up:** a translation with longer words must be looked at in these places

## U-169: The note of the map is narrower, and a very long hint is cut above the slots

- **Step:** execute 09-22, task 4, pictures
- **Kind:** design
- **Question or problem:** The note of the map reached under the notices. A hint with a long name of a target ran behind the slots and out of the window
- **Options:** move the notices and the slots; give the note and the hint a limit; accept it
- **Chosen:** the second. The note is 552 pixels wide. The hint shows as many whole lines as fit above the slots, then an ellipsis
- **Follow-up:** none

## U-170: The victory card stays below the open list of targets

- **Step:** execute 09-22, task 4, repair of 5-01
- **Kind:** design. It replaces the part of U-167 about the victory card
- **Question or problem:** By U-167 the card hides while the open list would cover a part of it. This also happened with our own texts: five targets, or four in a LAN game, took the whole card away. The UI contract says that the list is drawn above the card
- **Options:** keep the rule and name an exception in the contract; let the card stay and draw the list above it
- **Chosen:** the second, as in the contract. The list lies over a part of the card until it closes. The rally prompt still gives way, which only texts much longer than ours bring about
- **Follow-up:** none

## U-171: Two looks with texts of double length stay

- **Step:** execute 09-22, task 4, the sets `small-long` and `large-long`
- **Kind:** design
- **Question or problem:** With the artificial long texts two looks remain. In the camp window the short notice about the alarm covers the paper strip with the name of the tab and a part of the heading below it. In the LAN list the row of a session with another network version is higher than the list
- **Options:** give the notice another place and the row a limit; accept both
- **Chosen:** accept both. No word that a player needs is lost: the notice goes away by itself and the tab button above names the tab, the list scrolls, and the reason stands whole below the address field too. No text of this length is in the game
- **Follow-up:** none

## U-172: The first save comes from the host of a LAN run

- **Step:** execute 09-22, task 4
- **Kind:** scope. The orchestrator decided it, as the plan asks
- **Question or problem:** One save of format 1 becomes a tracked file that every later release must open. Which run does it come from?
- **Options:** a solo run; the host of a LAN run
- **Chosen:** the host of a LAN run, because it holds more than a solo save: several players, and the survivor that each one had. The file is the save of the first dawn of run `0e7a93fc-7e42-47d2-afb6-e524c8ff7af6`, which played the steps of the row `persistence.headless.lan.return` on commit `34234e0f`. U-173 says why it is no file of the row itself
- **Follow-up:** none. After the release the file never changes

## U-173: The first save is made with the steps of the row, not taken from a row

- **Step:** execute 09-22, task 4, the first save
- **Kind:** scope
- **Question or problem:** The plan wants a dawn save of the host from `persistence.headless.lan.return`. This row ends on day 1 and writes only a manual save and an exit save. Two other LAN rows write a dawn save. The one of `lan.join` goes back to a save that the test wrote itself, with two people and no player links. The one of `lan.loss` has a `combat.json` that the test changed, and no links either. No LAN row changes the run settings. The newest run of these rows was also made with a changed working tree
- **Options:** the manual save of `lan.return`; the dawn save of another row; a run of its own with the steps of `lan.return` and a kept profile folder, which the plan allows when the row leaves no save
- **Chosen:** the third. A script that is not tracked used the driver of the LAN rows. The host typed other values for all six run settings and the name "Case camp", three guests joined, the host walked to new ground, each guest left and came back once, and the run went on to its first dawn. The game wrote the file, and nobody changed a byte of it. The row `lan.return` passed on the same commit in run `b9994534-3d64-4ade-9f15-a8cbdd5b3f83`
- **Follow-up:** none

## U-174: A second save of format 1 comes from a fight, and was played by a script

- **Step:** execute 09-22, repairs of round 6, finding R6-03
- **Kind:** scope
- **Question or problem:** The first save has 28 empty lists, so a later step can forget a zombie or a squad without a red test. A second save costs the least before the release. No row keeps a save from a fight with the shipped rules: the rows of fights start from test scenes or change the files of the run
- **Options:** only name the gap in `saves.md`; a save of a row with a test scene; a run of its own with the shipped rules and settings
- **Chosen:** the third. A script that is not tracked used the driver of the LAN rows, hired people, built, sent a squad to a portal and saved at many moments. The file is save 17 of run `fc7c849f-955a-40dc-a81d-f22932710980` on commit `68c6e5c8`, because it has the fewest empty lists, 7 of 53, and all seven are empty in the first save too. Of the debug requests only `fixture-step` and `fixture-hold` were used. They move and stop the time and change nothing else. Nobody changed a byte of the file. Two earlier runs were tries: the first had 14 empty lists, the second stopped on day 1 because the script left a panel open
- **Follow-up:** none. After the release the file never changes. The seven lists that stay empty need a test of their own when a step touches them, and `saves.md` says so

## U-175: The window runs start beside one session that keeps building

- **Step:** execute 09-23, task 1
- **Kind:** test
- **Question or problem:** Ten other sessions were asked for a free desktop on 2027-01-01 at 02:53. Nine said yes by 03:00. One has a long unattended job for the same user and cannot stop its builds. It promised to open no window and to leave mouse, keyboard and desktop alone
- **Options:** wait for that job, which has no known end; stop it, which no session may do to another one; start, and repeat a row alone when only the load made it fail
- **Chosen:** the third. Window rows need the screen and the input, and every session agreed to leave both free. `basic.pure` passed in 293.5 s in the same night, with that session open. A limit does not change because of the load, and both results of a repeated row stay on the evidence page
- **Follow-up:** the daily video job of another session is due at about 13:06 and waits for our word, so no run may go on past that time without telling it

## U-176: The walk with long texts follows the repairs of 09-22

- **Step:** execute 09-23, task 2
- **Kind:** test
- **Question or problem:** Both rows `persistence.solo.surfaces` failed. Repairs of 09-22 changed how very long texts look, and nobody ran the walk after them. The signs on the step buttons of the settings end with an ellipsis (U-168), and so does the title of the list of targets (`740d33db`). The buttons of the in-run menu wrap, so its list scrolls and the last three buttons are not in the first picture
- **Options:** for the two texts: make their boxes larger, or let the judge accept an ellipsis there. For the menu: smaller buttons, or a second picture after the focus went down
- **Chosen:** the judge accepts an ellipsis on `Minus` and `Plus` of a settings row and on the title of the list of targets, and only on a long text of the inspection. A delivered text that is cut stays a fault in both places. The in-run menu has the second view `run-menu-end`. Each of its seven buttons is still judged in a picture. The game does not change
- **Follow-up:** the catalog still says 38 views and names only the camp and the bags for the ellipsis. The table had 36 views and has 37 now. No test compares these sentences. They can follow with the next change of the catalog

## U-177: The refused recall in the LAN row may take its picture twice

- **Step:** execute 09-23, task 2
- **Kind:** test
- **Question or problem:** `campaign.lan.rally` failed once with "changed before its image" and passed in the next run on the same commit. The row holds the messages back, and then all of them come at once. In the draw of the picture a warrior had just come to the edge of the area in which a figure is asked for, 27 units from the camera, and his figure came one draw later. The notice that the picture is about was right in that draw
- **Options:** leave it, because the second run passed; judge no figures in this picture; take the picture once more
- **Chosen:** the third, once and only for this message. `campaign-solo.cjs` does the same for the pictures of a clip. The second picture has the same rule, and it fails when the notice has gone
- **Follow-up:** none

## U-178: The small points of round 9 are repaired before the full pass

- **Step:** execute 09-23, task 2
- **Kind:** test
- **Question or problem:** round 9 read the two repairs of the window runs and found three P3. The second picture of the refused recall was also taken when the notice itself was wrong for one draw. A button that a scrolled list draws by only two pixels counted as in view. Some sentences about the ellipsis and the number of views were out of date
- **Options:** leave them, because a round without P0 to P2 is clean; or repair them now, before the full pass runs on this code
- **Chosen:** repair now. The second picture comes only for the message without a reason, which is the case of a late figure. Each named button of a view must be drawn whole, with one pixel of slack. The stricter judge passes on all 84 stored draws of two walks without a window. The catalog says 37 views and names all places for the ellipsis, which closes the follow-up of U-176
- **Follow-up:** none

## U-179: Two findings in the pictures of passed rows wait for the orchestrator

- **Step:** execute 09-23, task 2
- **Kind:** test
- **Question or problem:** the pictures of the three last window rows show two faults that no judge saw. The script clicks on "Join address" before the field has all typed letters, so one run joined `127.0.0.1:60`. The short names on the stash tiles run over their neighbours with the long test texts
- **Options:** repair both now, which changes code after the closed review and needs a new reader before the full pass; or write them down and leave the order to the orchestrator
- **Chosen:** the second. No delivered text is too long for its tile, and no player types and clicks in the same frame. What the rows assert is true. The repair of the script is one wait in `write`, as `survivors-rendered.cjs` has it. The repair of the tile is a width for its name, and a record of that text so that a judge can see it
- **Follow-up:** both repairs, each with a test that is red first. The one of the script is better done before the full pass: a slow frame can make the address too short, and then a `surfaces` row fails

## U-180: The typing helper waits for its text before the full pass, and the stash tiles stay

- **Step:** execute 09-23, task 2
- **Kind:** test
- **Question or problem:** U-179 left two findings. The helper `write` did not wait until the field shows the whole text. Short item names on the stash tiles run over their neighbours with the long test texts
- **Options:** repair both, one or none before the full pass
- **Chosen:** repair the helper, because on a slow frame it could make a row of the full pass fail for no fault of the game. `write` now waits until the field with the focus shows exactly the text. The stash tiles stay as they are: no delivered name is too long for its tile, and only the long texts of the inspection show the fault
- **Follow-up:** a later catalog with longer item names needs a width for the name on a tile. The final report names it

## U-181: A click on the list of targets follows a row that moved

- **Step:** execute 09-23, task 4
- **Kind:** test
- **Question or problem:** `campaign.solo.rally` failed in the full pass. A survivor left the reach between the draw that the script had read and its click. The list keeps its lower edge, so "Main building" moved down and the click met the title, which does nothing
- **Options:** a longer deadline; wait until the list stands still, which cannot hold because people keep walking; look and click again as a player does; change the game
- **Chosen:** the third, twice at most, and only when a draw after the click shows that the row has left the clicked place. A click that hits runs the same steps as before. A click that the game ignores on a row that stands still fails with the same message, and two tests check that. A target that has gone is an error. No deadline changed
- **Follow-up:** an independent reader, then the rows that the evidence page lists

## U-182: The runner test starts its hanging process from a short folder

- **Step:** execute 09-23, task 4
- **Kind:** test
- **Question or problem:** `verification.runner` failed in the full pass. Its case `runner.process.timeout` starts a process from the folder of the test assembly. That path has 261 characters in this worktree, and Windows refuses it. So the process failed at once, and the runner never reached its time limit
- **Options:** run the row in a checkout with a shorter name; file an issue and leave the row open; give the process a short folder
- **Chosen:** the third, one line in `RunnerProcessFixture.cs`. The process starts from the root of the test files. What the case asserts is the same. The fault is older than the phase, but it lies in a test and the repair is smaller than an issue
- **Follow-up:** an independent reader, then `verification.runner` again

## U-183: The rows of the target list move under the pointer, and the orchestrator decides

- **Step:** execute 09-23, task 4
- **Kind:** scope
- **Question or problem:** the cause of U-181 can meet a player too. When a target leaves the reach, the rows above it slide down by one row. A click in that moment does nothing or chooses the neighbour, and "Send squad" costs 25 money. The list is new in this phase and follows its contract
- **Options:** keep each row in its place while the list is open; take no mouse press for a short time after the rows moved, as the recall waits one second; file it; leave it
- **Chosen:** the executor changed nothing in the game. A change of the list reaches nearly every window row and needs the contract to change first. A draft of an issue is written. The best repair seems to be the second: it is small, and the keys stay as they are
- **Follow-up:** the orchestrator chooses between a repair in this phase, best before the rows run again, and an issue

## U-184: A click on the list of targets counts only where nothing has just moved

- **Step:** execute 09-23, task 4
- **Kind:** design
- **Question or problem:** U-183 left open whether phase 9 repairs the rows that move under the pointer. A click could choose the neighbour, and "Send squad" costs 25 money
- **Options:** file it; keep the place of each row while the pointer is over the list, which leaves holes and needs a rule for new rows; lock the whole list for a moment after each move; look only at the place of the click
- **Chosen:** repair it now, with the last one. A press counts when the same target, by kind and ID, stood at this point in every picture of the last 500 ms, or since the list opened. Otherwise it does nothing at all: no choice, no focus, no closing. So a row that did not move answers at once, also when another one comes or goes above it, and a new list answers at once. Several moves in a row each start the time anew. The same holds when the list changes its side, when a longer text pushes rows away, when the wheel scrolls, and for a click beside the list. Another text in a row is no move: the price of a squad is fixed, and a changed offer of a rally already waits a second. 500 ms is the time that the choices after a failed exit save wait. Only the press decides, and the release goes on to the world as before. Keys are as before. The record of a frame has two new values, `Still` and `Refused`, and the scripts read them
- **Follow-up:** an independent reader, then the rows that the evidence page lists. This settles the open point of U-183

## U-185: No key chooses for a moment after the focus of the target list passed on by itself

- **Step:** execute 09-23, task 4
- **Kind:** design
- **Question or problem:** an independent reader found that U-184 left the keys out. When the focused target goes, the focus passes to another row, and a key that is on its way down chooses this row. With the focus on "People and items nearby" that can be "Send squad" for 25 money. The reader also found that a script could take an ignored click for a missed one when any row moved later, and that no tracked test failed when the panel stopped asking for the rule
- **Options:** for the keys: no focus at all after its target went; the keys wait as the mouse does; leave it. For the end of the wait: only the time; also a focus that the player moves. For the scripts: repeat a refused key; never repeat a key
- **Chosen:** Interact, Enter, the Enter of the keypad, Space and a button of the mouse that has Interact choose nothing for 500 ms after the focused target went. It is the same time and the same class as for the mouse. Each further focused target that goes starts the time anew. Up and Down end it, and so does a click that counts, because then the player chose the row himself. In a list with one row an arrow moves nothing, so it ends nothing. The wheel only scrolls and moves no focus, so it ends nothing either. Escape closes at once, and a new list answers at once. The focus keeps its target when another row comes, goes or moves, so the keys answer then. A held key chose nothing before and does so still. The game has no input for a gamepad today: no action of one exists in the project or in the code. An action that is added later must go through `TargetKey.Choose` or the Interact command, and both obey. The record of a frame has two new values, `Steady` and `RefusedKeys`. Scripts without a window wait for `Steady` and never repeat the last key. A script with a window repeats a click only when the draws between the read draw and the one that has worked off the click show the move. So the words of U-181 on an ignored click hold from here on, also when something moves later. `TargetChoice.Point` is now the only way from a point to a row, and `camp.headless.walls` tries a late click and a late key in the real game
- **Follow-up:** an independent reader, then the rows that the evidence page lists

## U-186: An arrow just after the target list changed does not let a key choose at once

- **Step:** execute 09-23, task 4
- **Kind:** design
- **Question or problem:** the reader found that U-185 let an arrow end the wait. A player who wants the people presses Down, Down, Enter. A person leaves after the first Down, so the second one wraps to "Send squad", and Enter pays 25 money. When only a row without the focus goes, no wait started at all
- **Options:** each change stops the keys for 500 ms, which leaves them dead where a target flickers in and out of reach; an arrow starts its own wait; the wait belongs to the move of the focus and ends 500 ms after the last change before it
- **Chosen:** the last one, as the only rule. It replaces the part of U-185 that says what ends the wait. Whenever the focus moves, by itself or with an arrow, the keys wait until 500 ms after the last change of the targets or of their order. That covers the focused target that goes, because this is a change at the same moment. An arrow later than 500 ms after a change answers at once, and so does a new list. An arrow in a list with only one row counts too, because it was meant for a row that has gone. Later changes do not extend the wait while the focus stands. So a target that flickers leaves the keys of a player whose focus stands still alone, and after his last arrow they wait 500 ms at most. A click of the mouse that counts still ends the wait, because its target stood at the place for 500 ms. `Steady` and `RefusedKeys` keep their meaning for the scripts
- **Follow-up:** an independent reader, then the rows that the evidence page lists

## U-187: One notch of the wheel scrolls the target list by one row

- **Step:** execute 09-23, task 4
- **Kind:** design
- **Question or problem:** the reader of round 10 saw that the list of targets does not look at whether a button of the wheel goes down or up. As far as we know, the engine sends both for each notch on Windows, so one notch scrolls two rows. It shows only with more than five targets. The list is new in this phase
- **Options:** leave it; scroll on the press only and let the release go to the world; scroll on the press only and take both
- **Chosen:** the last one. `TargetKeys.OfMouse` decides it now like every other button, so a test without the engine covers it. The other surfaces that scroll use the scroll area of the engine: the map, the two pages of the in-run menu, the list of saves, the setup, the tabs of the camp, the site panel and the inventory. No other code of the game reads the wheel, so there is nothing else to repair. Buttons of the wheel cannot be given to an action
- **Follow-up:** an independent reader. Nobody has turned a real wheel over the list yet

## U-188: The limit of basic.pure stays although one run reached it

- **Step:** execute 09-23, task 4
- **Kind:** test
- **Question or problem:** run `b23317bc` ended `basic.pure` at its limit of 360 s. 3,695 of 6,126 tests had passed and none had failed. Another session made videos on the same PC. The tests that both reports name took 2.2 times as long as in the full pass, in all classes
- **Options:** a higher limit; split the row; keep the limit and run the row again alone on a quiet PC
- **Chosen:** the last one. In the full pass the row took 279.5 s, so the limit fits a quiet PC. A higher limit would hide a real slowdown, and plan 09-23 forbids it. The other session is the likely cause, but nothing measured its load. When the row reaches the limit again on a quiet PC, this reading is wrong, and the slowest tests are looked at
- **Follow-up:** `basic.pure` alone, after the other session has ended

## U-189: A row without a window that passed is not repeated for a change that its content cannot reach

- **Step:** execute 09-23, task 4
- **Kind:** test
- **Question or problem:** 74 of the 75 rows without a window passed on `db84866d`. Small changes came later. By its paths the catalog names 72 of the 75 again, which takes nearly an hour
- **Options:** repeat every row that the catalog names; repeat nothing; go through each change and repeat the rows that can run the changed lines
- **Chosen:** the third. The reasons for each change stand here, and everything that is not named keeps its pass
  - `e11b9d9f`, four reason texts in `TargetFocusTests`: only `basic.pure` runs this class
  - The wheel (U-187): the changed lines run only when a button of the mouse moves while the list of targets is open. Of the 75 rows only `camp.headless.walls` does that. The others send a button of the mouse only with a closed list, or none at all, and no row without a window turns the wheel. Keys take the same way as before
  - The place of the row in `takeTarget`: only rows with a window call it. The scripts without a window take nothing but the texts of the game from that file
  - The stand-in game and two comments: a test of the drivers, which is in no row, and comments in two scripts that do not change what they do
- **Runs again:** `basic.strict-build`, `basic.repository`, `basic.pure` and `camp.headless.walls`, and the 41 rows with a window, which have not run since the repairs at all
- **Follow-up:** the end of task 4. A later change is judged in the same way and not by this entry

## U-190: The rows that only the full pass ran keep their pass by content

- **Step:** execute 09-23, task 5
- **Kind:** test
- **Question or problem:** 59 rows have their newest pass from the full pass on `5e590908`. The list of targets was repaired after it, and by its paths the catalog names these rows for each change of the game. U-189 speaks only about the 75 rows that ran on `db84866d`
- **Options:** run the 59 rows again, about 56 minutes, 37 of the rows in a window; count the old pass without a word; keep it and say so
- **Chosen:** the third. The game changed only in the list of targets. In the logs of the full pass this list was never open in these rows. Two things back that up: the drivers of `gameplay-checks` and of the hub rows do not press the key that opens it, and all 11 rows of `persistence.headless` passed again after the first repair of the list. With a closed list four new values in the record of a draw are the only difference. [09-RENDERED-EVIDENCE](09-RENDERED-EVIDENCE.md) lists the 59 rows and calls each such pass "holds only by content"
- **Follow-up:** none. Who wants a run for each row on the last commit starts the full pass again, see "How to reproduce" there

## U-191: Both weights of the start screens come from the one font of the engine

- **Step:** execute 09-23, repairs after the UI check, W1 and N3
- **Kind:** design
- **Question or problem:** the contract wants 400 and 700. `StartLook.Text` set only the size and the colour, so all texts had the one weight of the font that the engine brings. That is Open Sans with the weight 600. Only the game title was made bolder
- **Options:** deliver two font files; make only the headings bolder; make both weights from the one font
- **Chosen:** the third. `StartLook.Weigh` gives each start screen a theme. Its normal text is thinner by 0.4 and its headings are bolder by 0.5, in the units of the engine. Measured stems: 0.090 em and 0.147 em instead of 0.115 em. A label of 24 px or more is a heading, and a button never is. New files would not cover names in every language
  - **Nothing is cut by it.** Normal text gets narrower, by about 1 %. A heading grows by 1.5 %, and the title is a little narrower than before. 40 Chinese letters at 24 px are 968 px wide instead of 960, and they need two lines as before. All labels with a name wrap
  - "Back" of the run settings and "Dismiss" of the recovery line have 20 px, because both are 144 px wide (N3). The second was not named in the finding. It breaks the same rule
- **Follow-up:** the rows with a window show it. A check in the native test of `lan-checks.network.discovery-profile` reads the weight of each text of the five screens

## U-192: Every sentence that tells a failure has the error colour

- **Step:** execute 09-23, repairs after the UI check, W2
- **Kind:** design
- **Question or problem:** rows and values had the error colour, but the sentence with the reason did not
- **Options:** colour only the five named lines; colour every line in these places; decide for each text whether it is an error
- **Chosen:** the third. Each writer of these lines must say whether its text is an error, and a static test refuses one that does not. The list stands in the contract, "Lines that tell a failure"
  - Also in the error colour: a profile that cannot be used, a run that did not start, a delete that failed, and a setting of sound, picture or buttons that was not kept
  - Not in the error colour: what somebody chose ("Join cancelled…", a host who closed the session), a request ("Choose a local profile") and each end after a defeat, because the run was over by then
  - The line about the last good save on the page of a failed exit is a comfort and no error. So it is now a label of its own, `ExitPage/LastSave`, in the usual colour. The words are the same
- **Follow-up:** none

## U-193: A new failure of saving takes each older result away

- **Step:** execute 09-23, repairs after the UI check, W3
- **Kind:** design
- **Question or problem:** "Not saved: …" could stand beside an older "Saved", and "Saved" could stand twice
- **Options:** keep one notice for all results of saving; take the older results away only at a failure; leave it
- **Chosen:** the second, with the rule in the contract, "Only one result of saving is true"
  - A new failure takes each older "Saving…", "Saved" and "Autosaved" and each older failure away at once, also a waiting one
  - **The other order:** a good save takes away the failure of its own kind, as before. The failure of an autosave stays beside a later "Saved", because nobody made that autosave good (D-11). Then the newer line is right, and the older one is still true
  - The same good result stands once. "Saved" and "Autosaved" may stand together
  - **The exit:** while the exit save runs and while its page tells a failure, no good result stands. An older failure stays
- **Follow-up:** none. One notice for everything would drop a failure that nobody has seen

## U-194: The entry notice stands in the lower band over a full screen, and the page of an exit takes it away

- **Step:** execute 09-23, repairs after the UI check, N1 and N5
- **Kind:** design
- **Question or problem:** "You now control Survivor 5." covered values and item tiles of an open camp window for 4 s, and it was seen behind the page of a failed exit
- **Options:** hide it while a window is open; move it into the stack of the other notices; give it the left end of the lower band
- **Chosen:** the third. The band is free there, and the other notices take the rest to its right. It is one line and as wide as its text. Its words, its time and its name in the records stay. The sentence still tells who the player is now, so it must not wait until the window closes
  - On the map it keeps its place. That look is known, and the lower row of the map is narrower
  - While an exit save runs and on the page of a failed exit it does not show. A new one waits until the play goes on
  - `bandsKept`, the judge of all pictures with a full screen, now refuses the sentence outside the band or over another notice
- **Follow-up:** none

## U-195: No file of the game is read above its limit

- **Step:** execute 09-23, repairs after the security check, T-09-46
- **Kind:** design
- **Question or problem:** `RootResources.Packaged` and `RootClientFiles.Bytes` read a whole file before anybody looked at its length
- **Options:** one limit for all; the limit of each kind of file
- **Chosen:** the second. `PackagedBytes` asks for the length first and reads one byte more than the limit at most, so the reader names the reason as before. Rule files and client files have 65,536 bytes, as in `Load`. Lists of pictures go through the same function and are up to 1.8 MB, so they have 2 MiB. A test reads each delivered file with its limit
- **Follow-up:** a list of pictures above 2 MiB needs a higher limit. The test says so

## U-196: The issues 46 and 47 no longer hold

- **Step:** execute 09-23, repairs after the security check
- **Kind:** scope
- **Question or problem:** issue 46 says that a save is refused after the highest health or stamina was lowered. Issue 47 says that the first camp event fails when the number of the events is at its end
- **Options:** repair again; close with proof
- **Chosen:** close both with proof, the format of the saves stays as it is
  - **46:** a save brings its own 17 rule files since 09-03 (D-06), so lower limits in the files of the game never meet an old save. The new test `Issue46_LimitsLoweredAfterTheSave_TheSaveStillOpens` shows it. The sentence of the specification about clamping speaks of settings that change under a save, and D-06 took the place of that
  - The check itself still refuses more health than the rules **inside the save** allow. That needs a save changed by hand, or a later conversion that changes the rules. The author of such a step has to clamp then
  - **47:** repaired in phase 8, `69fa4d95`. `SnapshotHistoryValidation.ValidateCounters` refuses such a save, and `SavedCounterTests` has two cases for this number
- **Follow-up:** the orchestrator sends `comment-46.md` and `comment-47.md`

## U-197: The local folders in a delivered file stay until the asset tools write it again

- **Step:** execute 09-23, repairs after the security check, NS-06
- **Kind:** scope
- **Question or problem:** `content/packs/scale-pilot.json` is delivered with seven full paths of the development PC, and `packs/guards.json` with one. They are from phase 4
- **Options:** change the text now; file an issue
- **Chosen:** file an issue. `pack-index.json` binds the file by size and hash, and the index makes the content identity of every peer and save. `docs/content/fields.md` and the evidence of phase 4 name the same hash. So it is no plain change of a text
- **Follow-up:** the orchestrator files `local-folder-in-delivered-file.md`. It should be done before the release

## U-198: Which pictures count as the second look of T-09-110

- **Step:** execute 09-23, repairs after the security check
- **Kind:** test
- **Question or problem:** the threat is a picture that is described without having been looked at. Its answer is one row for each picture and a second look of somebody else. The UI auditor saw 131 pictures of the persistence rows at full size and about 185 as small copies. The agent of plan 23 saw the window rows on sheets
- **Options:** count these looks as the second look; leave the threat open; look at a part of the 347 described pictures
- **Chosen:** the third. The two other looks were at other pictures, and nobody compared a row of the table with its picture. So they do not answer this threat, although they say a lot about the screens. Now 17 of the described pictures were opened at full size by an agent that wrote none of the rows, chosen by a fixed rule, and each was compared with its row. All 17 rows are right. The threat counts as closed with a thin proof, because 330 rows have no second look
- **Follow-up:** the creator may look at more. The pictures are in `.local/temp/pictures` until the cleanup

## U-199: Five notes of the UI check wait for the creator

- **Step:** execute 09-23, repairs after the UI check
- **Kind:** scope
- **Question or problem:** N2, N4, N6, N7 and N8 are notes and no broken rule
- **Options:** repair them now; leave them to the creator
- **Chosen:** leave them
  - **N2:** a guest reads "Unsafe" without the reason. The game does not tell a guest where the danger comes from. What a guest may know is a question for the creator
  - **N4:** the addresses on the page of the host and the one in the list of the guest can differ. This depends on the network cards of the PC, and the name of the run still identifies the session
  - **N6:** the page behind shines through the card of the menu a little. This is known from the pictures of 09-22
  - **N7 and N8:** the reason below the fold and the tab "CAMP ST" without dots show only with the long test texts
- **Follow-up:** the creator decides

## U-200: A failed search for LAN sessions is an error, a session that went away is none

- **Step:** execute 09-23, follow-up of the repairs, finding R10-08 of the fifth look
- **Kind:** design
- **Question or problem:** "LAN discovery is unavailable…" had the colour of "3 sessions". And what about "This session is no longer available…" in the same line?
- **Options:** both in the error colour; only the failed search; leave both
- **Chosen:** only the failed search. `FoundationBrowser.Failed` says it, and the line has the usual colour again when the search works
  - "This session is no longer available" above the list keeps the usual colour. A host closed his game, which is normal, and the player had only selected the row. After a press of Join the feedback line tells it as the reason of a failed join, and there it is an error as before
  - **Seen with it, not changed:** without a search every session leaves the list after 3.5 s. A player who had selected one then reads that it is gone. The failed search shows after the next Refresh or choice. The contract of phase 3 and its test want this order, and the sentence tells the player to refresh
- **Follow-up:** none

## U-201: The search for more sentences like this, and what it found

- **Step:** execute 09-23, follow-up of the repairs, finding R10-08 of the fifth look
- **Kind:** design
- **Question or problem:** a missed sentence came back once. Are there more?
- **Options:** read only the named line; go through all writers and all texts
- **Chosen:** go through all, from both ends. First every place in `foundation/menu`, `foundation/setup` and `FoundationRoot` that writes a text into a control, and every label of `Foundation.tscn`. Then every text of `en.json` with a word of failure, and where its key is used
  - **Found:** the sentence below "The run cannot start" ("The session could not start…", "The world could not be opened…") had the usual colour. It tells the failure, as the reason on the page of a failed exit does, so it has the error colour now
  - **Not changed:** the four parts of a wrong value. The contract gives the error colour to their title. The reason is one of four values there, and the sentence below only says what to do
  - **Not changed:** "… did not end normally" in the recovery line, which is an offer, and "The host does not answer right now" on the page for leaving, which can still change
  - The static test now looks at every label of the start scene that is written by its path, and not at two names. Only the name of the player, the address of a session and the recovery line may be written without saying whether they are an error
- **Follow-up:** a label that code makes itself is not seen by this test. Those are in the run settings, the Load screen, the loading screen and the in-run menu, and they were read by hand

## U-202: The list of the content is read with the limit too

- **Step:** execute 09-23, follow-up of the repairs, suggestion of the fifth look
- **Kind:** design
- **Question or problem:** `RootPlaces.OwnVersion` still read `pack-index.json` whole. So the title of U-195 was not true
- **Options:** the limit of the lists; a limit of its own
- **Chosen:** the limit of the lists, 2 MiB. The file has 227,569 bytes. A missing and a too large list end in the same way: a run alone works, nobody can host or join. The log now names the cause, `CONTENT_IDENTITY_MISSING` or `CONTENT_IDENTITY_TOO_LARGE`. The identity of the delivered list is the same as before
- **Follow-up:** none

## U-203: "Autosaved" may stand beside a failed exit when it is newer

- **Step:** execute 09-23, follow-up of the repairs, answer of the fifth look
- **Kind:** design
- **Question or problem:** U-193 says that no good result stands while the page of a failed exit is open. The world goes on behind that page, so a dawn can come and its autosave can be good
- **Options:** hide this notice; let it stand
- **Chosen:** let it stand. It is newer than the failure and true, and the line about the last good save on the page follows it. U-193 means only an **older** good result, as the contract says. The code already does this and did not change
- **Follow-up:** none

## U-204: Two rows more run again after this follow-up

- **Step:** execute 09-23, follow-up of the repairs
- **Kind:** test
- **Question or problem:** do the new changes reach a row that is not on the list of 87?
- **Options:** keep the list; add the rows that run a changed line and judge its result; add every row that the catalog names by its paths
- **Chosen:** the second, the rule of U-189 and U-190. `lan-checks.adapters.discovery` and `lan-checks.adapters.substitutions` are tests by name of `FoundationBrowser`, which changed. So the list has 89 rows: 60 with a window and 29 without
  - The screens that changed are judged only by rows that are on the list already. The content identity is made at every start, but from the same bytes it is the same value, and a test holds it
- **Follow-up:** both new rows passed on `f27fb408`, so the 87 rows of the first list are still to run. `basic.pure` passed on `8c223941` and runs again

## U-205: The text size of a button comes from its width, in one place

- **Step:** execute 09-23, repairs after the new pictures
- **Kind:** design
- **Question or problem:** the review found a wrong size on one button, and then the pictures showed it on five more. Each screen wrote its own number
- **Options:** repair the five; one rule in the code and a check over all buttons
- **Chosen:** the second. `StartLook.Size` takes the width of the place and gives 24 px from 200 px on and 20 px below. The native check asks every button of the five start screens and of every page of the in-run menu
  - It found the buttons − and + of the run settings too. They are 48 px wide and had 24 px. Now they have 20 px
  - Cancel, Keep and "Delete save" are wider than 200 px and became larger. A longer text makes each of them wider, so nothing is cut
  - The rows of the LAN list are buttons without a text of their own, so the check leaves them out
- **Follow-up:** a new start screen has to be added to the check by hand

## U-206: A warning has its colour in the text too

- **Step:** execute 09-23, repairs after the new pictures
- **Kind:** design
- **Question or problem:** "Not saved" and "lost connection" had the bar of a warning and the usual text colour. The contract asks for both
- **Options:** colour the text; change the contract
- **Chosen:** colour the text, with the same method as the lines of the start screens. It holds for all four kinds of warning: a lost player, a silent host, a stopped world and a failed save. The check asks each kind
- **Follow-up:** none

## U-207: The line about a chosen session keeps its place

- **Step:** execute 09-23, repairs after the new pictures
- **Kind:** design
- **Question or problem:** it stands 4 px right of and below the place where a refusal stands
- **Options:** move it; leave it
- **Chosen:** leave it. The contract does not speak about this place. The line stands on its own ground since phase 3, and the 4 px are the edge of that ground. Without them the letters would touch it
- **Follow-up:** none

## U-208: The label "Local profile" begins where its list begins

- **Step:** execute 09-23, repairs after the new pictures
- **Kind:** design
- **Question or problem:** a long name makes the list wider on both sides (U-126). With the delivered texts the label stayed at 320 px. With long texts it stood at the edge of the window
- **Options:** keep the label at 320 px; let it follow the list
- **Chosen:** let it follow. The contract gives both the same left edge. So the label also moves when only the name is long
- **Follow-up:** none

## U-209: Five views have no picture, and no new view is made for them

- **Step:** execute 09-23, repairs after the new pictures
- **Kind:** test
- **Question or problem:** the repairs of the two checks changed lines that no picture shows: "Autosaved", a failed search, an error of a profile or a setting, "Not saved" below "Save game", "Dismiss" of the recovery line
- **Options:** add views to the rows with a window; write them down as not proven
- **Chosen:** write them down. Each view needs its own fault in a running game, and a longer row. The coordinator asked for no new view. Five other views that were missing were found in the pictures of the other rows and are right
- **Follow-up:** the creator sees these views when he plays

## U-210: Ten rows run again after these repairs

- **Step:** execute 09-23, repairs after the new pictures
- **Kind:** test
- **Question or problem:** the catalog names 182 rows by paths for three small changes of the look
- **Options:** all of them; the rows that show a changed screen
- **Chosen:** the second, the rule of U-189 and U-190: the four of `basic`, the native check, and the five rows with a window whose pictures show each changed place. `basic.strict-build` and the native check passed already on `0af2d4f3`. The reasons for the others stand on the evidence page
  - The six rows of `verification` are named because the project file of the C# tests changed. It leaves one new file out that it never built, so the tests are the same
- **Follow-up:** somebody opens the pictures of the five rows

## U-211: The new look check is left out of a release build

- **Step:** execute 09-23, last runs
- **Kind:** repair of a fault of this phase
- **Question or problem:** `LookRegression.cs` of `0af2d4f3` is test code, but the game project compiled it into a release build too. There it uses classes that the project leaves out, so the release build failed. The full run of `basic.pure` found it (`5dae4a11-facd-480a-be82-c96b5a33b646`, 2 of 6,157 tests red). The seventh look of the review had not seen it
- **Options:** put the file into `#if DEBUG`; leave it out like the five files of its kind
- **Chosen:** leave it out in `KingdomZombies.csproj`, and name it in the list `_leftOut` of `CampaignFixtureTests` (`fc3b7962`). The list grew by the new file, and no check became weaker. `ExportRelease` builds with 0 warnings and 0 errors, and the 55 tests of the class pass
- **Follow-up:** `basic.pure` and `survivors.packaged` run again

## U-212: The phase waits for the checks of a person

- **Step:** execute-phase 9, verification of the goal
- **Kind:** verification
- **Question or problem:** the verification is `human_needed`. It found no gap: 5 of 5 criteria of the roadmap, 29 of 29 requirements with evidence. Seven checks need a person
- **Options:** wait for the creator; defer the checks and go on to the end of the phase
- **Chosen:** `verification_deferred_human`. The checks stand in [09-UAT](09-UAT.md), and the phase is not complete. The pull request stays a draft. `/gsd-verify-work 9` goes on. It affects phase 10, which brings the second computer, real Wi-Fi and listening, and the release
  - The verifier also named outdated sentences in four pages. They are corrected. `09-23-SUMMARY.md` still says 127 rows by content. That was true when the plan ended, and the report of the verifier is bound to that file, so it stays
- **Follow-up:** the creator runs `/gsd-verify-work 9`. Until then the pull request stays a draft

## U-213: The hosted checks were red since 2026-12-29, and nobody looked

- **Step:** after the verification, repair of the hosted checks of pull request 61
- **Kind:** mistake of the run
- **Question or problem:** "Basic game checks" on GitHub was last green on `658391d8` (run 52449694116, 2026-12-29). Since the next push, `e98dab95` (run 52458142757), no run was green. The run pushed on, finished all plans, the full pass and the verification, and noticed it only after the verification. No page of this phase said so before
- **Options:** say it only in the pull request; write it down here and on the evidence page
- **Chosen:** the second. All evidence of this phase came from one Windows PC, where these faults do not show. The causes stand in U-214 to U-217 and under "Hosted checks" on [the evidence page](09-RENDERED-EVIDENCE.md)
- **Follow-up:** after each push the run reads the result of the hosted checks, before it starts the next plan

## U-214: On Linux the game deleted a link that only looked like a save

- **Step:** repair of the hosted checks
- **Kind:** repair of a fault of this phase
- **Question or problem:** one C# test failed on Linux at each push. The log showed only its last line, `...istTests.cs:237`. That is `SaveListTests.List_LinkWithTheNameOfASave_IsNotSeen`. The rule says that the game never touches a link in the folder of the saves. `SaveFolder.IsLink` asked only `FileInfo.Exists`. That is false for a link to a folder. So Linux removed the link and answered "deleted". The folder behind it stayed. On Windows the removal failed by luck, so the test was green there
- **Options:** change the test; ask for both kinds of link in the game
- **Chosen:** the second (`56f5144c`). Version 0.1 runs on Linux too. The test now also asks `IsLink` itself for links, files, folders and places without anything. This part was red on Windows before the repair, so the fault can be seen here too
- **Follow-up:** the next hosted run has to show it on Linux. The name of the test comes from the place in the log and from reading. It was not seen on a Linux computer

## U-215: The test of the input driver says that it is on Windows

- **Step:** repair of the hosted checks
- **Kind:** test
- **Question or problem:** two tests in `persistence-window.test.cjs` call the real `driver` of `rendered.cjs`. It refuses every system but Windows, so `basic.repository` was red on Linux since 2026-12-31 (run 52913325063)
- **Options:** skip both tests outside of Windows; let the test name the system itself
- **Chosen:** the second (`ba554594`). The tests start no real program. They check the text that goes to the input program, and this is the same on every system. So nothing is skipped
  - A run with a made-up system name "linux" failed before with exactly `WINDOWS_ONLY` and passes now. 1,370 other tests of the scripts ran the same way, and none has this fault
- **Follow-up:** none

## U-216: A red row names its failed tests

- **Step:** repair of the hosted checks
- **Kind:** tool
- **Question or problem:** a red row prints only the last characters of its output. So no red hosted run said which C# test had failed
- **Options:** print the whole output; name the failed tests first
- **Chosen:** the second (`8a1029dd`), at most 50 names, for C# and for Node tests, with a test
- **Follow-up:** none

## U-217: basic.pure is faster, and its limit stays

- **Step:** repair of the hosted checks
- **Kind:** test
- **Question or problem:** the hosted Windows computer needed 4:34 to 6:07 minutes for the C# tests, and three runs ended at the limit of 360 s (52996579384, 53085152754, 53185878180). U-188 says what to do when the limit is reached again: look at the slowest tests
- **Options:** a higher limit; fewer cases; an optimized build; test classes beside each other; less repeated work
- **Chosen:** less repeated work. No test, case, assertion, step or range is gone, and the tests still run one after another
  - Files that tests only read are read once. Two source scans parse only the files that hold the searched word
  - The sweeps over the rule files load them thousands of times. These loads stand alone, so one test now runs its own cases beside each other. The same holds for falls, joins, starts of workers, arrows, and distances of a crowd
  - In `CampaignTableExtremesTests` only the first of four loads of a case goes over a camp with its walls. The other three go over an empty run
  - Three parts of the game did work twice, see U-218
  - Measured with the old and the new state in turns on this PC: two pairs of runs gave 309.7 s before and 218.9 s after on average, so 29 % less. The pairs differ much (23 % and 36 %), because another session worked on this PC. With only 4 processors it was 299.3 s before (2 runs) and 249.4 s after (3 runs), so about 17 % less
- **Not chosen:** an optimized build took 31 % less in one run of the old state, but the limits of `CampaignCostTests` were measured without it, and it would change the build that all other rows use. Test classes beside each other would disturb the tests that measure time. Both stay possible when the limit is reached again
- **Follow-up:** a hosted computer has fewer cores than the 16 of this PC, so the number with 4 processors tells more about it. The next hosted run shows it

## U-218: Three parts of the game do the same work only once

- **Step:** repair of the hosted checks
- **Kind:** design
- **Question or problem:** the profile of the tests showed work that the game itself repeated. A new run searched the whole stash again for each start item. A load wrote the checked rows to bytes and read them a second time. Each step sorted the living people many times
- **Options:** leave the game alone; remove the double work
- **Chosen:** the second (`ae0391c1`, `9351d142`, `ed064851`, `259625d3`). The results are the same: a test compares each start place with the search, for five sizes of a page. Another test compares both ways of a load for each field that is null or missing. Once it also compared them for all other wrong values. Both kept saves still open, and the format and `compatibility` 1 did not change
- **Follow-up:** because the game changed, the four rows of `basic` and the eleven of `persistence.headless` run again. The rows with a window keep their pass by content: no text, picture, rule or message changed

## U-219: Two more tests after the review, and the save rows with a window run again

- **Step:** review of the repair of the hosted checks
- **Kind:** verification
- **Question or problem:** round 11 of the review found no fault and made two suggestions: a link without a target, and a number without an end in a save. U-218 keeps the passes of all rows with a window by content, but the load of a save is code that changed
- **Options:** leave both; add the tests and run the rows of saving and loading again; run all rows with a window again
- **Chosen:** the second. Both tests passed at once, and no game code changed. The seven rows of `persistence.solo` and `persistence.lan` run again. All other rows with a window keep their pass by content, as U-218 says
- **Follow-up:** the next hosted run shows the link without a target on Linux

## Decision of the creator, 2027-01-02: the seven checks are good

The creator did the seven checks of [09-UAT](09-UAT.md) and reported: "all 7 checks are good". So the silence of a destroyed portal (U-03) stays, the judgements P1 to P4 of the hub navigation are positive, and the deferral of U-212 is over. There is no separate note for each check. The questions for the creator in pull request 61 have no answer yet and hold nothing up.
