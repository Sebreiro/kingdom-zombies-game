# Phase 8 decisions made without the creator

Run: `/gsd-autonomous --only 8`, started 2026-12-22. Rule: docs/workflow/unattended-decisions.md

## U-01: Keep the approved context and reconcile it with the current code
- **Step:** discuss
- **Kind:** scope
- **Question or problem:** The creator approved 08-CONTEXT.md and 08-SPEC.md on 2026-11-21, before Phases 5 to 7 were built and before the later refactors (feature folders, skeletal characters, new world proportions, identifiers named by purpose). Some file paths and defaults they name have moved or changed.
- **Options:** keep the approved documents and reconcile them during research and planning; discuss the phase again
- **Chosen:** Keep both documents. The locked requirements and the decisions D-08 to D-12 stand unchanged. Research maps every named path and default to the current code, and a conflict is decided in favour of the locked specification and recorded here as its own entry.
- **Follow-up:** none

## U-02: Remove the time countdown from the HUD clock
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** On 2026-11-30 the creator accepted a HUD clock with a countdown (Phase 7 UI contract, UA-5). D-10 and AC-52 of this phase, approved earlier, forbid a countdown.
- **Options:** follow the locked Phase 8 specification; keep the Phase 7 countdown
- **Chosen:** Follow the locked specification. The clock shows day, daylight or night, and stage; the sky motion shows progress. The last 30 seconds before night keep their emphasis with the text "Night is close" and no number. The tests that pin the countdown change in the same plan, with this entry as the reason. This replaces a later creator choice, so it needs the creator's attention at review.
- **Follow-up:** creator review at phase end

## U-03: Plan around pull request #36 and merge `dev` when it lands
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** The draft pull request #36 (quick task 261222-q4v) changes files this phase also changes: arrow flight with gravity and ground contact, bow draw, Escape opening an in-run menu, character sounds, the specification, content data, the test catalog and most drivers.
- **Options:** wait for it; merge its branch now; go on and merge `dev` when the creator has merged it
- **Chosen:** Go on. Start with the plans that do not touch its files. Do not build its features again and do not merge its unaccepted branch. Fetch `origin/dev` before every wave and before the content, driver and binding plans, and merge it when the pull request has landed. New drivers reset a run through one shared helper, so only that helper changes.
- **Follow-up:** merge `dev` after #36 lands; if it lands after the phase-end run, repeat the affected runs

## U-04: Who may join a squad, and which target counts
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The specification asks for a "ready side squad" and the next known portal. It does not say whether warriors of the other side can fill a squad, or what happens when the next living portal is not explored yet.
- **Options:** only warriors allocated to that side, or all warriors; block Send for an unexplored target, or allow it
- **Chosen:** Only warriors allocated to the rally's side join, because D-11 shows that side's stationed and ready counts. As the allocation balances both sides, the first squad needs about 15 available warriors; this is a balance fact for playtests. Send is blocked while the next living portal on the side is unexplored, with the reason "No known portal on this side", which does not reveal that one exists.
- **Follow-up:** none

## U-05: When a portal is free for its next release
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The specification finishes the current release before the next one, but does not say whether a release ends at its last spawn or at the end of its window.
- **Options:** the end of the release window; the last spawn
- **Chosen:** The end of the window. It keeps the configured pace between two waves.
- **Follow-up:** none

## U-06: Zombie and defender ranges the sources leave open
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The sources do not say what blocks a zombie, when a tower is exposed, when a portal counts as threatened for its defenders, or from where zombies shoot.
- **Options:** the values below; other values
- **Chosen:** Completed living walls block zombies. A tower is exposed when no such wall stands between it and the zombie. A portal is threatened while a living survivor is within 16 u of it or within 12 u of the defender. Bows and spit are used on nearby targets within 12 u; spit also reaches blocking structures and the main building up to its 16 u. Values that are not in a table yet go into the campaign configuration, so balance changes need no code.
- **Follow-up:** none

## U-07: What a run does after defeat
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The specification ends active play on defeat but does not describe the session afterwards.
- **Options:** stop time and commands and keep publishing the last state; close the session at once
- **Chosen:** Time stops, commands are refused, the last state stays readable and is still sent to guests, and leaving works. The step that ends in defeat still finishes its clock work. A new run is offered in solo and to the LAN host; a guest gets Main menu.
- **Follow-up:** none

## U-08: Remove dead zombies whose corpse is gone
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** Without a living limit, dead zombies would stay in the state and in every snapshot for the whole run.
- **Options:** remove the zombie's row together with its emptied corpse; keep every row
- **Chosen:** Remove the row when its corpse has been emptied and removed by the existing corpse rules. No corpse and no item is ever deleted to make room.
- **Follow-up:** none

## U-09: Step cost comes first and has a target
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** One step costs 84 ms today with 100 survivors and 300 walking zombies, and far more with many corpses, so the campaign would not be playable.
- **Options:** make the step cheaper early in the phase; leave it to the performance phase
- **Chosen:** Make it cheaper in the first wave, without a change of behaviour. The target is a median of at most 16 ms per step with 300 zombies, 100 survivors and 500 corpses in a Release build on the development PC. The reference-PC stress proof (REL-04) stays with its release owner.
- **Follow-up:** none

## U-10: Campaign data shape and specification amendment
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** The portal and assault table is larger than the game's document limit because it holds its own field documentation; the retired caps, warnings and sources are still in the data, two gate scripts, the specification and the planning documents.
- **Options:** move the documentation out of the table, or raise the limit; rename the defender delay field, or keep `warningSeconds`
- **Chosen:** Move the field documentation to the schema folder and keep the limit. Rename the defender field to `delaySeconds`. Remove the caps, the retaliation warning and the "every surviving portal" values together with their gate checks, and make the loader refuse the old values. Loader errors for the campaign tables name file, field, value and reason (AC-18). The specification gets one amendment section with the next free 17.x number after `dev` is merged. The old warning samples in the inspection hub stay as historical assets that the game never uses. The map key in the data becomes M.
- **Follow-up:** none

## U-11: Test scope for the phase
- **Step:** plan (research)
- **Kind:** verification
- **Question or problem:** How many LAN peers the new groups use, whether the 11 Phase 4 hand-off rows assigned to this phase become required, and whether config changes should select the data cases.
- **Options:** four or two headless peers; require the hand-off rows now or later; add an impact entry or name the cases by hand
- **Chosen:** Headless LAN rows run a host and three guests, window rows a host and one guest (the D-49 rule); the four-player window variants stay planned for Phase 11. All 11 hand-off rows become required now. The `asset-data` cases get an impact entry for config, schema and the specification. Each of the eight prohibitions gets a `node --test` proof with a bad and a good subject, and the same judges run on live scenario rows. The 240 s limit of `basic.pure` stays; its time is measured after each wave.
- **Follow-up:** none

## U-12: Small presentation choices
- **Step:** plan (research)
- **Kind:** design
- **Question or problem:** Points the specification leaves open for the client.
- **Options:** the recommendations of the client research; other choices
- **Chosen:** The rally without a wall stands at ±9 u, the authored sample. The portal destruction sound plays only as part of the world effect inside hearing range, without a caption or notice; the portal loop sound is not used, because it can be heard before the site is explored. The maps never show zombies. The victory card's Continue is a direct host call, because a normal action needs a living survivor. With only the victory card open, Escape never leaves the run; after #36 it opens the in-run menu. Zombie voices belong to #36; this phase adds only spit, acid burst, victory and defeat sounds. Placement and wording belong to the UI contract.
- **Follow-up:** none

## U-13: Ground contact and impacts for spit if #36 is still open
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** Ground contact and the impact list are features of pull request #36, and U-03 forbids building them twice. Spit needs both: without them it has no end on solid terrain and no splash (AC-15, AC-16).
- **Options:** build both for spit only with the names and shape of #36; wait for #36; leave spit without them
- **Chosen:** If #36 has not landed when the spit plan starts, build both for spit only, with the names and shape #36 uses, so the later merge keeps one version. This is a narrow exception to U-03. If #36 has landed, use its code.
- **Follow-up:** check for a duplicate when `dev` is merged

## U-14: Cost target for the public world build
- **Step:** plan (research)
- **Kind:** scope
- **Question or problem:** U-09 sets a target for the step only. The host also builds the public world in the same frame, twice per frame today, at about 20 ms for 300 zombies.
- **Options:** set a target for the build; leave it unmeasured
- **Chosen:** At most one build per published revision, with a median of at most 8 ms at 300 zombies, 100 survivors and 500 corpses in a Release build on the development PC.
- **Follow-up:** none

## U-15: Existing tests that change because the specification changes
- **Step:** plan (research)
- **Kind:** verification
- **Question or problem:** Some existing tests pin rules that the locked Phase 8 specification replaces. Without a record, a review could read their change as a weakened test.
- **Options:** list them here; explain each one only in its commit
- **Chosen:** These pins change on purpose, each in the plan that changes the rule, to an equally strict check of the new rule: the HUD countdown (`CampClockTests`, `CampCopyTests` and the camp drivers, U-02); guard posts at the nearest wall (`CampRolesTests`, R14); six public portals (`CampFixtureTests`, `CampSeamTests` and `camp.solo.night`, AC-26 and AC-51, now read through a host-only audit); 11 configuration documents (`CampDefinitionsTests`, R08); 19 activities (`CampTabTests`, R15); a zombie's body from a hash of its ID (`RigMotionTests`, R04). A test outside this list changes only with its own entry.
- **Follow-up:** none

## U-16: When a review round is clean
- **Step:** plan (research)
- **Kind:** verification
- **Question or problem:** Phase 7 spent many review rounds on remarks that were not defects. Research asked whether a round with only notes is clean.
- **Options:** notes do not need another round; every remark needs another round
- **Chosen:** Follow the code review page as written. Every finding P0 to P3 is resolved and its fix is reviewed. Questions and design suggestions are kept separate from findings; a round that has only those is clean.
- **Follow-up:** none

## U-17: UI choices the design contract settles
- **Step:** plan (UI contract)
- **Kind:** design
- **Question or problem:** The specification and context leave placement, wording and some input rules to the UI contract. The run is unattended, so the contract settles them as numbered assumptions UA-1 to UA-18 in `08-UI-SPEC.md`.
- **Options:** the values of the contract; other values
- **Chosen:** The contract's values, after its check. Those a player notices most: the minimap is a strip at the bottom edge; the expanded map opens with M in the camp window frame and M does nothing while another panel is open; the victory card takes mouse input only, so movement keeps working; the defeat screen ignores input for 500 ms, because a fight ends with clicks in progress; a guest whose host leaves after a defeat reads the result in the menu; there is no caption system, because each new sound has a visible event. A LAN guest's victory card stays until the host continues.
- **Follow-up:** creator review at phase end

## U-18: Two more test pins that change on purpose
- **Step:** plan (UI contract)
- **Kind:** verification
- **Question or problem:** The controls line gets "M: Map", and new texts are added. Tests pin the exact line and the number of required texts, and U-15 does not list them.
- **Options:** change the pins to the new exact values; leave the map key out of the controls line
- **Chosen:** Change the pins to the new exact values in the plan that changes each text: the controls line in the headless driver and in the camp driver self-tests, and the count of required texts in `CampCopyTests`. They stay exact checks. This extends the list of U-15.
- **Follow-up:** #36 changes the same line; keep one version when `dev` is merged

## U-19: The protocol number pinned in a test
- **Step:** plan (pattern map)
- **Kind:** verification
- **Question or problem:** The campaign changes the LAN message format, so the protocol number rises. `CampWireTests` pins the current number and the refusal of the previous one, and U-15 does not list it.
- **Options:** raise both numbers in the test; keep the old protocol number
- **Chosen:** The wire format plan raises the pinned number and the refused previous number together. The test still proves that peers with different versions are refused. This extends the list of U-15.
- **Follow-up:** #36 also raises the number; take the next free one when `dev` is merged

## U-20: Phase story, plan count and the step target
- **Step:** plan (outline)
- **Kind:** scope
- **Question or problem:** The planning mode asks for a user story, and the ROADMAP goal is not written as one. The outline also asks whether the step target with 500 corpses stays, because the prototype missed it (29.8 ms).
- **Options:** use the outline's story, or leave the goal as it is; keep the target, or lower it
- **Chosen:** Use the outline's story. It restates the goal and adds nothing; the ROADMAP goal stays. The phase has 42 small plans in 20 waves. The step target of U-09 stays. If the first plan misses it, that plan reports its numbers and the remaining cost by part, and a new entry here decides what follows; the target is not moved silently.
- **Follow-up:** none

## U-21: Archers and structures
- **Step:** plan (plans)
- **Kind:** design
- **Question or problem:** U-06 lets zombies shoot at nearby targets and lets spit reach structures. It does not say what a zombie archer does at a wall when no survivor is near. The main building also has no authored rectangle for contacts.
- **Options:** archers also shoot the blocking wall and the main building; archers use fists on structures; archers wait
- **Chosen:** Archers also shoot the blocking wall and the main building within the same 12 u, with real arrows from their belongings, and use fists when the arrows are gone. Otherwise they would stand at a wall for ever. Contacts with the main building use the 0.25 u box that arrows already use.
- **Follow-up:** none

## U-22: Four players in window tests
- **Step:** plan (plans)
- **Kind:** verification
- **Question or problem:** The UI contract wants a rendered proof that four player markers at one place on the minimap stay readable. U-11 allows one host and one guest in window runs.
- **Options:** run four game windows; prove the four markers without a window
- **Chosen:** The window run shows two markers. Unit tests of the map view prove the places of four markers. The run with four windows stays planned for Phase 11.
- **Follow-up:** four-player window run in Phase 11

## U-23: More existing tests that change because a rule changes
- **Step:** plan (plans)
- **Kind:** verification
- **Question or problem:** Writing the plans against the code showed more pins of replaced rules than U-15 lists.
- **Options:** list them here; explain each one only in its commit
- **Chosen:** These change on purpose, to an equally strict check of the new rule. Guard post at the camp border (R14): the setup of `CampHaulTests.HaulWarrior_AtPost_HaulsAndReturns` and of `CampEquipmentTests` E068, E069, E071, E072 and E073, where the post moves from 0 to -9 u. Two new camp actions (R15): the count of 8 in `CampAttachmentTests` and `CampSeamTests` becomes 10, with two more request rows. Hand-off rows of this phase (U-11): the owner list of `HandoffActivation_OtherOwners_KeepTheirRowsAndGroups` loses owner 8.
- **Follow-up:** none

## U-24: Existing tests that change with the message format and the published world
- **Step:** plan (plans)
- **Kind:** verification
- **Question or problem:** The new message format and the filter for unexplored ground change exact values that existing tests pin. U-15, U-18, U-19 and U-23 do not list them.
- **Options:** list them here; explain each one only in its commit
- **Chosen:** These change on purpose and stay exact checks. Protocol number: the pins in `SurvivorsPublicationTests` (gameplay version) and `FoundationLanProtocolTests.InvalidDocuments`, together with the one of U-19. A removed `Encode` argument: the calls in `CampCoherenceTests` and `CampWireTests`; what they check stays. Stage in the clock and explored portals only: the exact clock text, the exact portal text, `SeededCamp` and `CampCollections` in `CampWireTests`; the hand-made portal row in `WorldProportionTests`; the clearing case of `camp-headless.cjs`; `publicWorld` in `survivors-headless.cjs`, which must also leave out portal health.
- **Follow-up:** none

## U-25: Behaviour that only unit tests can prove
- **Step:** plan (plan check)
- **Kind:** verification
- **Question or problem:** AC-56 asks for scenarios of all phase behaviour. Some parts cannot be reached in a running game, or only by luck: standing on the far side of a living portal (AC-04), and the random choice of the survivor a player gets after a death (AC-41). Parts of three more checks have the same problem: two portals destroyed in one moment (AC-25), the loss of an inner wall and a wall finished while warriors walk (AC-36), and the choice of the squad when more than eight warriors are ready (AC-40).
- **Options:** add a fixture that places a survivor there; prove these parts with unit tests of the real rules
- **Chosen:** Unit tests. The only way to the far side leads through a living portal, which blocks at every jump height, and destroyed portals never return; a fixture would only test itself. The near side and the passage of zombies are proved live. For AC-41 a live row shows a squad member taken over by a late guest; only the random draw after a death stays a unit test. AC-25, AC-36 and AC-40 have live rows for everything else; `08-VALIDATION.md` ("What only Tier 1 proves") names each part and its test.
- **Follow-up:** none

## U-26: The morning step misses the target, and its time check depends on the load of the PC
- **Step:** execute (08-01)
- **Kind:** scope
- **Question or problem:** Two results of 08-01 need a decision (U-20). The night steps meet 16 ms (8 and 12 to 15 ms). The morning step with 500 corpses costs 20 to 24 ms. The remaining cost sits in two questions that work far too much: a gatherer builds and checks a whole inventory to ask whether one unit of food fits, and each person who waits for equipment reads every item of the world to find the few in the stash. Also, the new ordinary time check of the morning failed in 7 of 16 runs of the same code, only because other programs used the PC. The hosted CI would fail in the same way.
- **Options:** accept 20 to 24 ms; add one small plan for the two questions. For the check: raise the limit, remove the check, or measure the processor time of the steps instead of the time on the clock
- **Chosen:** One more plan, 08-43, right after 08-01. The target of 16 ms and the limit of 160 ms stay. The ordinary check compares the processor time of the test process for one step with 160 ms, because time that other programs take is not a cost of the game. 08-43 must prove that the check still fails when a removed scan comes back. The check is new in this phase, so no older test changes. The phase now has 43 plans in 20 waves.
- **Follow-up:** if the morning still misses 16 ms after 08-43, a new entry decides with its numbers

## U-27: One more small change for the morning step
- **Step:** execute (08-43)
- **Kind:** scope
- **Question or problem:** After 08-43 five of six Release runs of the morning are at most 16 ms (12.9 to 15.2 ms), and one is 17.0 ms at 93 % load of the PC. Later plans add work to each step. The largest rest is the search of the haulers for a free cell: `RunCombatRefill.CellIn` reads every item of the world for each container. The ordinary check passes in 22 of 22 runs, but its values reach 115 ms of 160 ms, mostly because of background compilation, and the hosted CI can be slower.
- **Options:** accept the result; let the search read only the content of the container; more warm-up steps for the ordinary check; a higher limit
- **Chosen:** Change the search with a lookup by container in the item index, as an addition to 08-43, and give the ordinary check more warm-up steps. The target of 16 ms, the limit of 160 ms and the scenes stay. The target counts as met when all six Release runs of the morning (three with the PC as it is, three at full load) are at most 16 ms.
- **Follow-up:** 08-23 measures again with real zombies. The ordinary check finds a returned search for each person and corpse, but not each smaller slowdown; the Release measurement finds those

## U-28: A stash deposit is not checked for items of an old saved layout
- **Step:** execute (08-43)
- **Kind:** bug
- **Question or problem:** `RunCampPolicy.Deposit` puts an item into the stash with its current footprint and does not check the result. For an item of a saved layout with another footprint, the inventory check of the step would refuse the result and throw, and the run would stop. Found by reading the code; no test reproduced it. A player cannot reach it today, because only tests restore a run snapshot.
- **Options:** fix it in this phase; file it for Phase 9
- **Chosen:** File it. The code is older than this phase, no requirement of this phase needs it, and the right fix belongs to the rules for legacy layouts (SAVE-07, SAVE-08), because two existing checks contradict each other there. Phase 9 needs the fix before saves can be loaded.
- **Follow-up:** issue #39 (affects Phase 9)

## U-29: The step target is met and stays under watch
- **Step:** execute (08-43)
- **Kind:** scope
- **Question or problem:** U-27 asks whether the target counts as met. All six morning medians are at most 16 ms: 9.0 to 9.9 ms with the PC as it was, 13.3 to 14.9 ms at full load. The night scenes need at most 9.3 ms. But when only the timed scenes run in the process, the morning needs 17.1 to 18.1 ms at full load, because the code is less warm.
- **Options:** accept; optimize the camp tick further now
- **Chosen:** Accept, by the rule that U-27 set before the measurement. Full load of all cores by other programs is not the normal case of a player. 08-23 measures with real zombies and has the last word; it must expect little room in the camp tick at full load.
- **Follow-up:** 08-23

## U-30: The threat ranges stay in the configuration
- **Step:** execute (08-03)
- **Kind:** design
- **Question or problem:** The ranges of 16 u and 12 u at which survivors count as a threat (U-06) are only in `portals-assaults.json`. Section 17.7 of the specification could name them too.
- **Options:** leave them in the configuration; add a line to section 17.7
- **Chosen:** Leave them. U-06 is a choice of this run and no decision of the creator, and section 17.7 holds only the creator's decisions. The field documentation describes both values.
- **Follow-up:** none. The number 17.7 leaves 17.5 and 17.6 to the pull requests #36 and #38

## U-31: What the loader of the campaign tables leaves open
- **Step:** execute (08-04)
- **Kind:** scope
- **Question or problem:** (1) A wrong `id` or `version`, a repeated property or broken JSON gives a short message such as `header`, without the value and the reason. All tables share this check. (2) The radius and the lifetime of the bloater stain are in `zombies.json`, but the plan of the effects would keep them as constants in the code, so a change in the file would do nothing.
- **Options:** (1) change the shared check now, or leave it; (2) keep constants with an equality test, or load the values
- **Chosen:** (1) Leave it. AC-18 asks for file, field, value and reason for wrong rows, times, limits and references, and these messages exist. The messages for a whole file belong to DATA-03 in Phase 9. (2) Load both values; 08-25 does it, because the specification forbids balance values that only the code knows.
- **Follow-up:** Phase 9, DATA-03

## U-32: Odd campaign states that a snapshot may still hold
- **Step:** execute (08-06)
- **Kind:** design
- **Question or problem:** The checks of a restored campaign refuse every state that the plan lists. A few odd states are not on the list and are accepted, for example two explored spans that touch, or a wave with a defense number above the counter of its portal.
- **Options:** refuse them now; decide when the rules that write these states exist
- **Chosen:** Decide later. The rules do not exist yet, so a check now could refuse a state that a later rule makes on purpose. 08-33 tests the finished campaign and adds a check where a state cannot come from the rules.
- **Follow-up:** 08-33

## U-33: Protocol number 5, and the new picture values of pull request #36
- **Step:** execute (08-08)
- **Kind:** design
- **Question or problem:** `dev` has protocol 3 and the unmerged pull request #36 already uses 4 for another format. #36 also sends a strike count, the bow draw, eating and reaching for each actor, and the compact rows of the zombies do not carry them.
- **Options:** number 4 or 5; add all new values to the compact rows, only those a zombie needs, or none
- **Chosen:** Number 5, so that two different formats never share a number, also if #36 merges later. When #36 is in `dev`, the merge adds to the compact rows only the values that the picture of a zombie uses. The public world build meets its target of U-14 with little room (5.7 and 6.4 ms of 8 ms; one earlier run on a busy PC needed 8.7 ms), so rows stay small.
- **Follow-up:** the merge of #36

## U-34: The in-run menu of #36 together with the campaign screens
- **Step:** execute (merge of #36)
- **Kind:** design
- **Question or problem:** #36 brought a menu that Escape opens during a run. The interface contract already says that Escape opens it while only the victory card is open, and that Escape does nothing on the defeat screen. It does not say what happens to a menu that is open when the run is lost.
- **Options:** the menu stays above the defeat screen; the menu closes
- **Chosen:** The menu closes, also when it shows its sound page or its leave question. The defeat screen takes all input, and its own button is the only way on. A menu that offers "continue" makes no sense in a lost run.
- **Follow-up:** 08-30

## U-35: Sound of a blow that meets a wall, a building or a portal
- **Step:** execute (merge of #36)
- **Kind:** scope
- **Question or problem:** #36 gives a blow a hit sound only when a character flinches. A zombie that breaks a wall, or a squad that attacks a portal, is silent at the moment of the hit.
- **Options:** leave it; new sounds; one of the existing sounds
- **Chosen:** 08-32 plays an existing impact sound of the game for such a blow, at the place of the hit and inside the limits for sounds at the same time. No new sound is generated. If no existing sound fits, it stays silent and is listed as a known gap.
- **Follow-up:** 08-32

## U-36: One limit for the number of zombies in a wave
- **Step:** execute (plan correction)
- **Kind:** design
- **Question or problem:** The content loader accepts up to 10,000 zombies for a portal and a wave, but the check of a restored campaign refuses more than 1,000. A changed table could start a run that cannot be restored later. The delivered table is far below both limits.
- **Options:** raise the limit of the restore check; lower the limit of the loader
- **Chosen:** The loader accepts at most 1,000, the same constant as the restore check, with a test. A run with more could not keep its speed anyway.
- **Follow-up:** 08-15

## U-37: The sound test of a spit that hits a survivor changes
- **Step:** execute (plan correction)
- **Kind:** verification
- **Question or problem:** `CharacterSoundTests.Spit_AtASurvivor_LeavesTheMouthAndSplashes` of #36 expects the splash at the moment of the strike, because a spit had no flight then. With this phase a spit flies and lands later (R06, AC-15). U-24 does not list this test.
- **Options:** keep the splash at the strike; let the test follow the flight
- **Chosen:** The test follows the flight and stays exact: the release 48 to 66 ms after the strike, the splash in the frame of the impact and the cry right after it, each once.
- **Follow-up:** 08-32

## U-38: A table with a weapon factor that a restore would refuse
- **Step:** execute (08-10)
- **Kind:** design
- **Question or problem:** The loader accepts a weapon factor of a zombie type up to 100, but the restore check refuses raw damage above 10,000. A changed table could write a save that cannot be loaded. The highest delivered value is 43.2.
- **Options:** leave it; raise the restore limit; the loader refuses such a table
- **Chosen:** The loader refuses a table in which the strongest weapon times the highest factor is above the restore limit, with a test. It is the same kind of gap as U-36 and is closed in the same plan.
- **Follow-up:** 08-15

## U-39: Core plans first while the pull requests #38 and #40 are open
- **Step:** execute
- **Kind:** scope
- **Question or problem:** The draft pull request #40 (visual fixes, 2026-12-23) changes the start of a run, the figures of characters, the title of the map and the sounds. It also adds the sound of a blow on a wall that U-35 plans. #38 brings a new style for all windows. The client plans 08-13 and 08-24 to 08-32 would write the same files.
- **Options:** go on in the planned order and merge later; do the core plans first and the client plans after both pull requests are in `dev`; wait
- **Chosen:** Core plans first: 08-11, 08-12, 08-15, 08-16, then 08-14 and the other core plans up to 08-23. 08-14 runs before 08-13; its two small client changes meet no open pull request. 08-13 starts when #40 is in `dev`, or when nothing else is left. The part "wall and building" of U-35 is left to #40, and 08-32 adds only the portal, with the way #40 uses.
- **Follow-up:** merge `dev` when #38 and #40 land; correct 08-32

## U-40: Four older tests whose setup does not fit the new guard posts (open)
- **Step:** execute (08-11)
- **Kind:** verification
- **Question or problem:** R14 moves the post of a guard from the camp center to the wall or refuge of its side and lets it answer at 15 u. Four existing tests put a guard at the old post, and no entry names them: `CampRefillTests.UpkeepAct_DefendingArcher_FallsBackAndPileIsAdopted`, `CampReservesTests.Phase07_E080_MealsRefillsAndDropsCommitOnce`, `CampEquipmentTests.Equipment_ManualChoice_CreatesNoLock` and `CampEquipmentTests.Phase07_E074_PlayerLeaseAndManualChangesConverge`. They are red. A trace showed no bug in the game.
- **Options:** change only the setup of the two shared helpers (`ArcherDropPersists`: a wall far out on the left, so that the archer takes the right side; `ManualChoiceIsReplaced`: the stash beside the new post) and keep every check; leave the tests red
- **Chosen:** Open. The permission check of the session blocked the change of `CampRefillTests.cs`, so the creator decides. The recommendation is the first option. Until then the four tests stay red, and so does the hosted check.
- **Follow-up:** the creator's answer; it must be settled before the pull request can be ready

## U-41: Three tests of this phase that expect a zombie to stand still
- **Step:** execute (08-16)
- **Kind:** verification
- **Question or problem:** Plans 08-10 and 08-15 wrote tests before zombies could walk. Three of them pin a zombie that stays at its place, or a record that does not depend on its weapon: `ZombieArchetypeTests.Archetype_Partition_GivesTheSamePositionAndStamina`, `RegularWaveTests.NightTwo_Tracer_ReleasesOneWavePerSide` and `CampaignDefinitionsTests.Phase08_E054_QueuedWaveKeepsItsInputs`. These tests were created on this branch; no test of `dev` is touched.
- **Options:** make the zombie stand still in the tests; let the tests follow the rule
- **Chosen:** The tests follow the rule and stay exact. The first expects the exact place of the walking brute after 1.5 s, the same for one step, small steps and a restore. The second checks the portal at the moment of the release, and later a place on the way to the camp. The third compares everything except the stop position when the quality of the weapon differs, and checks the stop position against the reach of the weapon.
- **Follow-up:** none

## U-42: The headless case `camp.headless.walls` waits for a guard at the wrong side (open)
- **Step:** execute (long checks after 08-16)
- **Kind:** verification
- **Question or problem:** The case builds only the left wall and waits until its single warrior guards it. Under R14 the first warrior goes to the side with the shorter way, here the right refuge, and a single warrior is not moved to the other side. The case fails at this wait, so its later steps (arrows on the wall, fall back, rebuild) do not run. The game follows the specification (AC-35, E094).
- **Options:** recruit two warriors in the case and use the one of the left side, with all checks kept; leave the case red
- **Chosen:** Open, together with U-40, because it is the same kind of change to an older test. The recommendation is the first option.
- **Follow-up:** the creator's answer

## U-43: Tests that this phase wrote itself may follow a later rule of this phase
- **Step:** execute (08-17)
- **Kind:** verification
- **Question or problem:** Plans of this phase write tests before all rules exist, and a later plan can make their setup outdated. Now `PortalBarrierTests.Phase08_E011_NoPortalNoBarrier` (08-14) fails: one survivor destroys one portal each second, and since 08-17 the retaliation reaches this survivor at the third portal. U-41 was the same case. One entry for each such test stops the work without a gain.
- **Options:** one entry for each test; one rule for all tests that were created on this branch
- **Chosen:** One rule. A plan may change a test that was created on this branch by this phase when the new rule of the specification makes its setup outdated. The test keeps every check and stays exact, the change is in its own commit, and the summary of the plan names the test, the reason and the change. The review of the whole phase (08-40) looks at each of them. For `Phase08_E011_NoPortalNoBarrier` a different survivor strikes each portal. Tests that exist on `dev` are not covered: they still need their own entry.
- **Follow-up:** 08-40 checks the list

## U-44: A tower archer keeps shooting at the nearest zombie
- **Step:** execute (08-18)
- **Kind:** scope
- **Question or problem:** Plan 08-18 lets a tower aim at a zombie that struck it, also when another one is nearer. Section 8.1 of the specification, AC-37 and the existing test `Phase07_E142` say that the nearest target comes first and that the attacker wins only at equal distance.
- **Options:** nearest first, as the specification says; the attacker always first, with a change of the specification and of a test of `dev`
- **Chosen:** Nearest first. The specification wins over a plan, and no test of `dev` changes.
- **Follow-up:** none

## U-45: One more plan for the step cost of the morning with real zombies
- **Step:** execute (08-23)
- **Kind:** scope
- **Question or problem:** With 300 real zombies, 100 survivors and 500 corpses the morning step needs a median of 17.2 to 18.3 ms in Release; the target of U-09 is 16 ms. The other scenes need 3.7 to 8.0 ms. The parts of 08-23 cost at most 1.0 ms together. The rest is the camp tick (about 7 ms) and the arrow flight with the movement of all bodies (about 6 ms). A trial that skips zombies too far away in `RunVitals.AddDangerStops` gave 14.7 to 15.7 ms with equal digests, so its room is only 0.35 ms, and the screens of this phase still add work to a step.
- **Options:** accept 18 ms; take only the trial; one more plan with the trial and the camp tick
- **Chosen:** One more plan, 08-44, right after 08-23 and before the client plans: the trial, proven with edge tests at the border of the danger range, and the dearest work of the camp tick. The target of 16 ms, the limit of 160 ms, the scenes and all digests stay. The aim is a median of at most 13 ms in the two dearest scenes, so that some room is left. The target counts as met when both are at most 16 ms in all Release runs of the plan. The phase now has 44 plans.
- **Follow-up:** 08-42 measures the frame time of the crowd in a window

## U-46: The creator's answer to U-40 and U-42
- **Step:** execute (08-11)
- **Kind:** verification
- **Question or problem:** May the setup of the five older tests of U-40 and U-42 follow the new guard posts?
- **Options:** the three setups of U-40 and U-42; leave the tests red
- **Chosen:** Decided by the creator in the chat on 2026-12-23. (1) `ArcherDropPersists`: no far wall. The setup writes the right side of the archer directly, as `WarriorAllocationTests.Rows` does, with every position and check kept and a comment on the thin margin (16 u to the second zombie, 15 u engagement range). It must be run on the present head first. (2) `ManualChoiceIsReplaced`: `GuardBesideStash`, with the exact check at 19,999 and 20,000 ms kept. (3) `camp.headless.walls`: two fighters, the checks follow the second, and one new check that the first guards the right refuge. This answers U-40 and U-42.
- **Follow-up:** a later check of `camp.headless.walls` that does not fit the new rules is not covered and goes back to the creator

## U-47: Two more savings in 08-44, and no longer warm-up
- **Step:** plan (08-44)
- **Kind:** scope
- **Question or problem:** U-45 names the trial of 08-23 and the camp tick. The profile of the planner shows two more causes: the search for a haul source that the hauler already knows, inside the camp tick, and the full calculation of each arrow against each body, outside of it. It also shows that the order of the tests changes the medians, because the first scenes of a run are less warm.
- **Options:** only the camp tick, with medians mostly at 12 to 14 ms and one run at 21.8 ms; also the arrow rule, 10.5 to 13 ms. For the measurement: more warm-up steps, or none
- **Chosen:** All four changes, because the results stay equal and the target gets room. The scenes and the warm-up stay as they are, so that the numbers stay comparable.
- **Follow-up:** none

## U-48: A warrior goes on only to a hostile that it answers
- **Step:** execute (08-11)
- **Kind:** bug
- **Question or problem:** The archer setup of U-46 failed on its first run and showed a bug that `dev` has too: after a kill, `RoleDuty.Engage` walked the warrior one step toward the nearest hostile at any distance. One long step brought it within 15 u of the next zombie, and it fought. In the game a step is one frame, so the effect is very small.
- **Options:** a different test setup; an issue on GitHub; repair it in this phase
- **Chosen:** Repair it here (`1b58ae5e`) with a new unit test. R14 of this phase owns the rule which hostile a warrior answers, and 08-11 had given the limit to only one of its two places. The digests of `dusk-small` 150 and 200 change because of it; the new values are in `08-11-SUMMARY.md`. The measured margin in the archer test is 2 u (17 u to the second zombie, 15 u range), not 1 u as U-46 says: a range of 16 u still passes and 17 u fails.
- **Follow-up:** 08-40 looks at `CampActionPhase.Strike`, which also has no distance limit

## U-49: The campaign screens follow the redesign of pull request #38
- **Step:** execute (merge of `dev` with #38)
- **Kind:** scope
- **Question or problem:** The UI contract was written before #38. Section 17.6 of the specification, requested by the creator, gives the screens inside a run a new look, lets the inventory and the camp window cover the whole screen, and hides the rest of the HUD under them. It does not name the campaign surfaces. UA-1 says that the minimap strip stays visible under panels, and the contract gives the expanded map the frame of the camp window, which that window does not use any more.
- **Options:** keep the old look and rules of the contract; follow 17.6; make the expanded map a full screen too
- **Chosen:** Follow 17.6. (1) Map, minimap strip, clock, squad panel, victory card and the defeat screen take the new look: theme of `FoundationInventoryArt`, colours of `StylePalette`. Player colours on the map stay. (2) The strip belongs to the HUD, so it is hidden while the inventory or the camp window is open, and it stays with the site panel. This changes the reason of UA-1, not the place of the strip. Night warning, damage flash, victory card and defeat screen still appear over a full screen. (3) The expanded map keeps its frame (24, 112, 1232, 528) and the HUD around it.
- **Follow-up:** the open client plans and the UI contract are corrected after `08-MERGE-NOTES.md`, section 10

## U-50: Open points of the corrected client plans
- **Step:** plan (correction after #38 and #40)
- **Kind:** scope
- **Question or problem:** The correction of the 20 open plans left four choices. (a) 08-13 builds rigs only for figures near the camera, but the judge `builtAppearance` of the older window drivers waits until every figure has one, so each window case with a far gatherer or corpse would wait for ever. (b) The transfer notice (y 141 to 183) and the victory card (from y 160) overlap for 2 s. (c) A clock text of several lines needs a place in the HUD row under a full screen. (d) 08-30 has a fifth task: refused join of a lost run, end of the respawn queue, checks left open by 08-09.
- **Options:** (a) skip figures 27 u or farther away, keep all rigs, or report figures in another way; (b) card below the notice, accept the overlap, or move the notice; (c) up to three lines between y 646 and 718, grow upward, or cut the text; (d) keep it in 08-30 or split it off
- **Chosen:** (a) The judge skips figures at 27 u or farther and still asks for every nearer one, because far figures are outside the picture. (b) The card starts 8 px below the notice. (c) Up to three lines. (d) It stays in 08-30, in its own commits.
- **Follow-up:** 08-42 looks at all four in the window

## U-51: One self-test of the window drivers gets more time
- **Step:** plan (08-40)
- **Kind:** verification
- **Question or problem:** `CampStash_MainBuildingReach_OpensCampOnStash` (from `dev`) switches its scene with a real timer of 300 ms inside a budget of 400 ms. It failed once on the hosted Windows machine and passed on the next commit.
- **Options:** a larger budget for this one peer; leave it as it is
- **Chosen:** A larger budget for this one peer, with every check kept. The budget there is only the longest wait for a scripted scene, not a property of the game.
- **Follow-up:** 08-40 does it

## U-52: The zombie bodies load before the first zombie appears
- **Step:** execute (08-13)
- **Kind:** scope
- **Question or problem:** The first zombie of each of the seven bodies stops the game for 74 to 104 ms, because its scene is loaded at that moment (measured without a window). The stop is older than this phase, but until now a run showed few zombies. With the campaign it would come when the first wave arrives.
- **Options:** leave it and look at it in the window run; load all bodies while the run is prepared; load them in the background
- **Chosen:** Load all bodies while the run is prepared, before the first picture of the world, where a short wait is normal. 08-40 does it with its own test and commit, and writes down how much longer the start takes. If the start becomes longer than 1 s through this, 08-40 loads them in the background instead.
- **Follow-up:** 08-40 does it; 08-42 looks at the first wave in the window

## U-53: What the public world hides on unexplored ground, beyond the plan
- **Step:** execute (08-24)
- **Kind:** behavior
- **Question or problem:** The plan names zombies, portals and shots as facts that no peer gets from unexplored ground. It does not name three cases that would still tell something. (a) A generated pile or corpse there. (b) The ID of a hidden zombie or pile as a target of a guard, a person or an impact. (c) A spit in the typed arrows, which an older test of this phase did not expect.
- **Options:** (a, b) hide them too, or send them because no screen shows them; (c) adapt the test, or keep spit in a list of its own
- **Chosen:** (a) No `Loot` row until its ground is explored. (b) The target becomes null; a null target of an impact is accepted only for a survivor. (c) Spit is part of the typed arrows with its type, as the plan says; `SpitAndAcidTests.PublicWorld_Spit_IsNoArrow` follows it (U-43). The driver check `convergence` now also fails when a compared member is missing.
- **Follow-up:** 08-40 reviews it

## U-54: The repair of U-51 comes earlier
- **Step:** execute (between 08-24 and 08-25)
- **Kind:** verification
- **Question or problem:** The self-test of U-51 failed a second time on the hosted Windows machine, at `97bf8eae`. Until 08-40 every push could be red by chance, and a real failure could hide behind it.
- **Options:** repair it now; repeat the hosted run each time and wait for 08-40
- **Chosen:** Repair it now as U-51 says: 5,000 ms for this one peer, every check kept. With a timer of 700 ms the old budget fails with the message of the hosted run, and the new one passes.
- **Follow-up:** none; 08-40 has nothing left to do for U-51

## U-55: The spit is painted green and flies head first
- **Step:** execute (08-25)
- **Kind:** behavior
- **Question or problem:** The packed picture of the spit is purple, and its drop falls down. The UI contract asks for the packed green. A plain tint of purple with green gives a nearly black red that is hard to see at night, and the drop would fly sideways.
- **Options:** paint its shape in the packed green with a small shader and turn the head into the flight; plain tint, as the inspection hub shows it; a new picture
- **Chosen:** The shader and the turn. The picture and the packed colour stay as they are.
- **Follow-up:** 08-42 looks at it in the window, also at night

## U-56: The ruin stands at its portal, and the beam of the destruction keeps its direction
- **Step:** execute (08-26)
- **Kind:** behavior
- **Question or problem:** (a) An older offset put the ruin of a portal 31 u beside its portal and 3.4 u above the ground; the plan would have placed the destruction clip with the same offset. (b) The packed clip has a beam 68 u long that goes to the right at all six portals: toward the camp on the left side and away from it on the right.
- **Options:** (a) repair both places, or keep the offset; (b) keep the direction, or mirror clip and ruin by side
- **Chosen:** (a) Clip and ruin stand at the portal, on the ground, with a test. (b) Keep the packed direction until somebody has seen it in the window.
- **Follow-up:** 08-42 looks at the beam on both sides and mirrors it only if it looks wrong

## U-57: Sun and moon get darker with the night light, and new names of the sky
- **Step:** execute (08-27)
- **Kind:** behavior
- **Question or problem:** The plan darkens every layer of the world at night. That includes the sun and the moon, so the moon has about 60 to 75 % of its brightness. The plan also did not name some parts that the sky needs.
- **Options:** keep the light on every layer; leave sun and moon out of it
- **Chosen:** Keep it on every layer, as the plan says, until somebody has seen it. New names: `SkyKey`, `SkyLayer`, the node `Sky/Backdrop`, and `Night`, `PhaseStartedAt` and `PhaseEndsAt` of `CampaignWorld`.
- **Follow-up:** 08-42 looks at the moon at night; if it looks dull, it becomes an exception in `SkyCycle.Tinted`

## U-58: Window tests find map markers in the picture
- **Step:** execute (08-28), plans 08-32, 08-38 and 08-39
- **Kind:** verification
- **Question or problem:** Both maps draw their markers, tokens and ticks themselves. They are no controls, so the draw record of a window run has neither a marker nor the rectangle of the strip. Three judges of 08-38 and 08-39 expect them there, and no plan would have added them.
- **Options:** record the rectangles and check the markers in the picture; one control for each marker, only for the tests
- **Chosen:** Rectangles and picture. 08-32 adds six names to the draw record (strip, map, its picture, rally panel, victory card, defeat screen). `markersOf` and `tokensSpread` read the place from `campaign.Map` and look for the colour in the picture. This proves what a player sees, and the game gets no parts for tests only.
- **Follow-up:** 08-32, 08-38 and 08-39 are corrected

## U-59: Small choices of the rally panel
- **Step:** execute (08-29)
- **Kind:** behavior
- **Question or problem:** The plan and the UI contract leave four cases of the rally panel open. (a) A refusal arrives, but the offer has changed since the press and its number fits no longer. (b) What the right column shows while a squad returns. (c) A player leaves the rally and comes back within one second, and the offer has changed. (d) What the frame record says about the action while a squad returns.
- **Options:** (a) show the old number, or a general text; (b) empty, the old order, or the next portal; (c) act at once, or wait; (d) no action, or `Send`
- **Chosen:** (a) "The offer changed." (b) The next portal and the planned squad, because the next order is what a player can prepare. (c) The full second of waiting counts again, so nobody pays for an offer that they have not read. (d) `Send`, blocked, with its reason.
- **Follow-up:** 08-42 looks at the panel in all states

## U-60: Small choices of the victory card and the defeat screen
- **Step:** execute (08-30)
- **Kind:** behavior
- **Question or problem:** The defeat screen takes all input, so that nobody clicks through it. (a) Then a button that was pressed when the run ended never learns that the pointer left or that the mouse was released. (b) The plan does not say what the focus keys and Enter do in the first 500 ms, in which the buttons are blocked. (c) With the expanded texts two buttons side by side can be too narrow.
- **Options:** (a) let motion and releases through, or take everything; (b) take the keys, or let them act; (c) smaller text, or buttons under each other
- **Chosen:** (a) Mouse motion and releases pass. A press never does. (b) The screen takes these keys until the 500 ms are over. (c) On both surfaces the buttons stand under each other at full width as soon as one needs more than half.
- **Follow-up:** 08-42 looks at both surfaces; 08-40 looks at a guest whose connection drops after the defeat

## U-61: How the portal setup for tests answers
- **Step:** execute (08-31)
- **Kind:** verification
- **Question or problem:** (a) The test action `fixture-portal-attack` can be refused, and a refused test action was never acknowledged, so a scenario waited for ever. The plan wanted `FoundationFixtureEntry` untouched. (b) With the receipt key of the plan (`fixture.portal`) a run with such a hit could not be restored.
- **Options:** (a) acknowledge the refusal, or let the scenarios avoid it; (b) a key that a restore accepts, or a wider check of the restore
- **Chosen:** (a) A refused action is acknowledged, with its answer in `runAction.status`. (b) The receipt uses the ID of the survivor with generation 0; the check of the restore stays as strict as it was. Both exist only in builds for tests: a real release build has none of their names.
- **Follow-up:** 08-34 has one sentence more

## U-62: Which campaign sounds a player does not hear
- **Step:** execute (08-32)
- **Kind:** behavior
- **Question or problem:** The plan says that the victory is heard everywhere, and that a blow on a portal sounds. It leaves open (a) a victory whose card does not show, because it is already closed or because a defeat comes in the same moment, and (b) a survivor who strikes beside a portal but looks away from it, while another one hits it.
- **Options:** (a) play the sound anyway, or only with its card; (b) count everybody in reach, or only who looks at the portal
- **Chosen:** (a) The sound follows its card, so nobody hears a victory on the defeat screen. (b) Only a survivor who looks at the portal, because several stand at one portal and the blow would else sound at the wrong one.
- **Follow-up:** 08-42 listens to all campaign sounds

## U-63: A lost key press in the camp window is repaired in this phase
- **Step:** execute (after 08-32)
- **Kind:** bug
- **Question or problem:** `camp.headless.lan.races` failed once in three runs with `SUBJECT_TIMEOUT camp tab People`. The test is right, the game is wrong: when the item pages of a guest arrive just after the window opened, `FoundationInventoryWorkspace.Draw` builds all buttons again. A key or mouse button that is held in that moment gets its release on a new button, so the press does nothing. In the kept run the key goes down in frame 418, the next frame needs 48 ms, and the release comes in frame 420. The code is older than Phase 8.
- **Options:** file an issue and leave it; change the driver so that it waits; repair the game
- **Chosen:** Repair the game now, with a test that fails before. The end of the phase needs this case to pass every time, a driver that waits would only hide the fault from the tests, and the scenarios of 08-34 to 08-39 use the same window. No issue, unless the repair turns out to be large.
- **Follow-up:** own commits before 08-33

## U-64: Which changed saves of a campaign are refused (answer to U-32)
- **Step:** execute (08-33)
- **Kind:** design
- **Question or problem:** U-32 left open which campaign states a restore refuses although they are well formed, because the rules were not finished then.
- **Options:** refuse every state that no rule can make; refuse only those that do harm; accept them all
- **Chosen:** Refuse the ones that can break a run or stand for damaged data: explored spans that touch, a defense wave above the counter of its portal, a portal counter that the run cannot have reached, two started waves of one source, squad members out of order, and counters above 1,000,000,000. Three harmless states stay accepted: a night wave of a later day, a retaliation for a living portal, and `LastNightDay` of today in daylight. They can cost the run one wave and never make one twice.
- **Follow-up:** four older test setups of this phase that put a defense wave in by hand now count it too (U-43); no check in them changed

## U-65: One test method for each edge case of the specification
- **Step:** execute (after 08-33)
- **Kind:** verification
- **Question or problem:** Eight edge cases (E001, E002, E109, E110, E112, E113, E114, E151) had two test methods with the prefix `Phase08_E...`. The census tool allows one for each edge, so it stopped.
- **Options:** join the two methods; give the second one a plain name; let the tool accept several
- **Chosen:** The second method of each pair has a plain name now and tests exactly the same. Its comment still names the edge. The tool stays as strict as it was for the phases 6 and 7.
- **Follow-up:** none

## U-66: The night scenario brings a crowd, so that zombies really reach the camp
- **Step:** execute (08-34)
- **Kind:** verification
- **Question or problem:** `campaign.headless.nights` must see zombies of night 2 reach a wall or a defender on both sides. A regular night wave of stage 0 sends one zombie each 15 s to a side, and archers usually kill it 5 to 10 u before it meets anybody. So the row passed or failed by chance.
- **Options:** make the judge accept a zombie that dies on its way; a camp without archers and nothing else; bring more zombies at the same time
- **Chosen:** The judge stays as it is. The row buys only melee warriors and hits both second portals 70 s before the night, so their defenders arrive together with the first zombies of the night. Only the regular waves are judged. After that the arrival was seen on both sides in 4 of 4 runs.
- **Follow-up:** balance remark for the creator: the first real nights are easy for a camp with archers. This follows the numbers of the specification, so nothing was changed

## U-67: Warriors do not carry loot while their side is attacked
- **Step:** execute (after 08-35)
- **Kind:** bug
- **Question or problem:** In a headless siege by day nearly all 24 warriors of both sides went to corpses on the left, 60 to 90 u away, while twelve zombies came from the right. Nobody stood at the right wall, and the main building fell. `HaulDuty` lets a warrior at its post start a trip by day when no zombie is within 15 u. Section 7.3 of the specification says "Warriors defend or follow their current assault order before hauling". Before this phase no zombies came by day, so nobody saw it.
- **Options:** leave it and only build stronger camps in the scenarios; stop trips as soon as a wave is ready or released; stop them while an attacking zombie is on the warrior's side
- **Chosen:** The last one, in its own commit before 08-36. A warrior starts no trip while a living zombie in Attack stands on explored ground on its side. A warrior on a trip without cargo goes back to its post then, and one with cargo brings it to the stash first. A waiting wave or a zombie on unexplored ground does not count: warriors that stop their work would else warn the player of silent defenders and of a retaliation (D-03, D-08), and would show hidden zombies. Workers, gatherers and hunters stay as they are.
- **Follow-up:** own commits before 08-36; digests with zombies by day may change

## U-68: Warriors still do not go for a spitter in front of the wall
- **Step:** execute (after 08-35)
- **Kind:** design
- **Question or problem:** A spitter hits a wall from 16 u. A guard stands 3 u inside the wall and goes only for a zombie within 15 u, so no warrior goes for that spitter. One stood there for 150 s in a headless run. A wall of tier 1 falls to one spitter in about a minute, one of tier 3 in about nine.
- **Options:** leave it; guards also go for a zombie that hit a structure of their side in the last 5 s
- **Chosen:** Leave it. Section 7.4 gives 15 u as the distance at which a warrior goes for a zombie, and section 8.1 gives the towers 20, 24 and 28 u. A tower stands 4 u behind its wall, so each tier reaches a spitter there, and the player can shoot it too (four shots in the real game). Spitters come in regular waves from day 4 on.
- **Follow-up:** balance remark for the creator: without a tower or a player a wall falls to a single spitter

## U-69: Two more actions for test builds
- **Step:** execute (08-37)
- **Kind:** planning
- **Question or problem:** The LAN scenarios must show that the host refuses a guest who asks to damage a portal, but the game did not send such a request from a guest at all. And the buttons of the victory card and the defeat screen take only the mouse, while a game without a window writes no places for a pointer.
- **Options:** prove both only in unit tests; add two actions that exist only in test builds
- **Chosen:** The two actions. A guest can send `fixture-portal-attack`, which the host always refuses, and `click-control` makes a real press of the left button in the middle of a named control. Both stand in `_testOnly` of `CampaignFixtureTests`, and a real release build has neither name.
- **Follow-up:** none

## U-70: Marks of the own camp are not hidden places
- **Step:** execute (08-37)
- **Kind:** planning
- **Question or problem:** The judge for hidden places compares each mark on the map with the explored ground. In the scenario mode `camp-siege` border, tower and wall of the camp can stand outside of it, because the mode builds them at once.
- **Options:** explore the ground around them in the mode; leave the own camp out of the judge
- **Chosen:** Leave the own camp out. The rule of the specification is about unexplored portals and live enemies. In a normal run the players know the ground of their own camp.
- **Follow-up:** none

## U-71: The picture of the damage tint belongs to the defeat row
- **Step:** execute (08-38)
- **Kind:** planning
- **Question or problem:** The plan wanted the picture of the strip under the damage tint in the window row `campaign.solo.night`. The player has to be hit for it. In the mode `camp-siege` no stand-in shoots, and a player who waits in front of the wall for a hit died there in the dry run.
- **Options:** add a ranged stand-in to `camp-siege`; take the picture in `campaign.solo.defeat`, whose mode has one
- **Chosen:** The defeat row. It proves the same picture and changes no scenario mode. The other checks of the night stay in the night row.
- **Follow-up:** none

## U-72: A new view of the host keeps a guest connected after the end of a run
- **Step:** execute (08-39)
- **Kind:** bug
- **Question or problem:** After a defeat the public state no longer changes. A guest counted only a newer public state as a response of the host, so each guest lost the connection ten seconds after every defeat. A test of `dev` says on purpose that a repeated state is no response.
- **Options:** count a repeated state too, and change that test; count each view that the guest accepts
- **Chosen:** Count each accepted view. Each view has a new number, and the host sends one every 100 ms, also after the end. The test of `dev` stays as it is. A silent host is still lost after exactly ten seconds.
- **Follow-up:** own commit `d9c3a561` with a test that failed before; 08-40 reviews it

## U-73: In the window row of the rally the host wins the race, and a relay delays the guest
- **Step:** execute (08-39)
- **Kind:** verification
- **Question or problem:** The plan let the host lose the race for the last squad. That cannot happen: the host owns the state and never sees an old offer. And a guest presses at an old offer only if the message of the host is still on its way, which is luck on one PC.
- **Options:** wait for luck; let the guest win; join the guest over a relay on this PC that holds the messages of the host for a short time
- **Chosen:** The relay, with the host as winner and the guest as the one who reads the refusal. While the relay holds the messages, the figures of the guest are late, so the two pictures of the refusal do not check how old the figures are.
- **Follow-up:** none

## U-74: A zombie keeps its strike place at what it struck
- **Step:** execute (08-40)
- **Kind:** bug
- **Question or problem:** Only a limited number of zombies may strike one person or one structure at the same time (DT-05). A zombie that struck a person and then turned to another one took its place with it. So a fourth zombie could strike the first person in the same interval, and nobody could strike the second one. In 300 random groups the limit was broken in one.
- **Options:** leave it, because it is rare; save what each zombie struck last
- **Chosen:** Save it. The place stays at the struck target until the strike interval ends. Every saved survivor has one more optional member, `StruckId`; saves without it still load.
- **Follow-up:** commit `1776bddf` with three tests; all digests of `CampaignCostTests` were taken anew, and without the new member 20 of 23 equal the old ones

## U-75: Nobody strikes a target out of reach after the first target died
- **Step:** execute (08-40)
- **Kind:** bug
- **Question or problem:** U-48 left one point open. When somebody else killed the target in the same step, an archer, a warrior or a civilian in danger struck at the next hostile without a look at the distance.
- **Options:** leave the one lost strike; use the same limit as for the choice of the target
- **Chosen:** The same limit: 16 u for an archer, 15 u for a warrior, 12 u for a civilian. It is checked at the moment of the strike.
- **Follow-up:** commit `a502ce62`; no digest changed

## U-76: The defeat screen stays when the connection drops
- **Step:** execute (08-40)
- **Kind:** bug
- **Question or problem:** When the connection of a guest breaks after a defeat, the game empties his world at once but waits 10 s for the host. The defeat was read from that world, so the screen closed for up to 10 s, and then the menu came.
- **Options:** go to the menu at once; keep the defeat on the screen until the host is given up
- **Chosen:** Keep it. Only the fact of the defeat is kept, nothing else of the old world, and only until the next world arrives.
- **Follow-up:** commit `f178580f` with a test of a real host and guest; a real broken cable between two computers was not tried

## U-77: The regular check runs all self-tests of the drivers
- **Step:** execute (08-40)
- **Kind:** verification
- **Question or problem:** The self-tests of the camp, campaign and window drivers ran in no regular check. And the older camp and survivors drivers could stop for no reason when more than 256 records arrived at once.
- **Options:** run them only by hand; add them to `basic.repository`. Keep the old reader, or use the safe one of the campaign drivers
- **Chosen:** Add them: all 15 files need 28.7 s of 180 s. The two older drivers use the safe reader now. No judge, limit or expected value of a driver of `dev` changed, and each got one self-test more.
- **Follow-up:** commits `e106ba01` and `60fa2e48`

## U-78: Long notices, counted for later translations
- **Step:** execute (08-40)
- **Kind:** behavior
- **Question or problem:** All English notices fit. With the longer test texts, which stand for later translations, a refusal of the rally needs four to five lines while the UI contract says three. And a long notice of the camp window stays on one line and leaves the screen, although the comment of `StyleDecor.Notice` promises that it wraps.
- **Options:** leave both for a translation; shorten the test texts; allow five lines and repair the wrapping
- **Chosen:** The contract allows up to five lines with the longer test texts, and `StyleDecor.Notice` measures the text with its font. English pictures do not change.
- **Follow-up:** 08-40 repairs it

## U-79: The analyzer tests ask for the reference assemblies once
- **Step:** execute (08-40)
- **Kind:** verification
- **Question or problem:** On the hosted Windows machine `basic.pure` was cut off at its limit of 240 s: 2,541 tests had passed, none had failed, the rest did not run. Repairs of the setup of this phase's tests brought it from more than 240 s to 159 to 193 s on this PC, which is not enough margin for a slower machine. The largest part left is `AnalyzerVerifier.References()` from `dev`: it starts msbuild for each verification and always gets the same answer.
- **Options:** a higher limit; several test processes at the same time; keep the answer for the whole test process
- **Chosen:** Keep the answer. The question and its two checks still run once in each process. No test, input, expected value or limit changes. Measured: 96 to 99 s with all 2,575 tests.
- **Follow-up:** none

## U-80: Older inventory code is made faster for the step of the campaign
- **Step:** execute (08-40)
- **Kind:** scope
- **Question or problem:** The new scene `siege-day` (300 zombies attack both sides by day while 52 people haul) needed 15.7 and 17.7 ms for a step. The target is 16 ms (U-09). Much of the time went to code of `dev`: the search for a free cell, the check of a whole inventory, and the plan of a hauler.
- **Options:** accept the scene at the limit; make these three parts faster without a change of results
- **Chosen:** Make them faster, in three commits (`9ce7cf81`, `3f4f4a2a`, `855cd613`) with own tests that compare the results. The step needs 9.0 ms now, and all 24 digests are equal. The setup of tests became faster for the same reason.
- **Follow-up:** the review of 08-40 reads these commits with care, because every inventory rule goes through them

## U-81: The package check and the content gates follow the changed tables
- **Step:** execute (08-40)
- **Kind:** verification
- **Question or problem:** Some expected values of older checks changed without an own entry. The package check lists 10 configuration documents instead of 6. The content gates have new hashes of the changed specification sections (7.4, 9.5, 13.1, 13.2), new field counts (4,711 instead of 4,716) and six reasons that keep a squad at home instead of three.
- **Options:** keep the old values, which the new tables cannot meet; accept the new ones with an entry
- **Chosen:** Accept them. The game loads the four campaign tables now, for the same reason as `CampDefinitionsTests` in U-15. The gates follow the amendment that U-10 decided, and the reasons stand in section 17.7 of the specification. Two checks of removed values are replaced by a check that refuses these values.
- **Follow-up:** the review of 08-40 checks that no gate became looser

## U-82: The seed of a run is a secret of its own
- **Step:** review (08-40, round 1)
- **Kind:** bug
- **Question or problem:** The seed that decides the type and the belongings of every zombie was a plain hash of the session ID, and each guest gets that ID. A changed guest client could compute all future zombies. T-08-35 had accepted guessable rolls as a low risk, because it did not know that this is so easy.
- **Options:** accept it; give each run a random seed that never leaves the host
- **Chosen:** The host makes a random secret for each new run. The campaign uses it, and also the two older rules with the same pattern (which survivor a dead player gets, and the first animals), as far as no saved format changes. Tests pass a fixed value. The seed was already saved, so a restored run needs nothing.
- **Follow-up:** a test proves that two runs with the same session ID get different seeds

## U-83: An arrow over unexplored ground is not public
- **Step:** review (08-40, round 1)
- **Kind:** behavior
- **Question or problem:** The arrow of a survivor was public everywhere, but its hit on unexplored ground was not. An arrow that disappears in the air therefore shows where a hidden portal or zombie stands.
- **Options:** accept it; show the arrow only over explored ground; let a false arrow fly on
- **Chosen:** Show it only over explored ground. Explored ground reaches 24 u around each survivor, which is as far as the screen of that player shows, so an arrow normally ends outside the picture. A hit on a portal is public only when the portal is.
- **Follow-up:** `CampaignWireTests.Spits_AndImpacts_AreSplitAndFiltered`, a test of this phase, changes with it

## U-84: A guard goes to the stash for better gear and for arrows
- **Step:** review (08-40, round 1)
- **Kind:** bug
- **Question or problem:** Without walls a guard stood in the middle of the camp in `dev`, beside the stash, and so he took better gear, arrows and food by the way. This phase moved his post 9 u outward (R14), and since then he does it no more. Behind a wall he never did it, also not in `dev`. Section 7.2 of the specification wants it everywhere.
- **Options:** move the post back; start the trip to the stash that already exists for an empty quiver
- **Chosen:** Start the trip, with and without walls: when the stash holds a better item, when an archer has less than half of his reserve of arrows, or when a guard has no food left. Only while no hostile is near, his side is not attacked, and at most one guard of a side at a time.
- **Follow-up:** changes the behaviour of `dev` behind a wall

## U-85: A melee warrior strikes only what his weapon reaches
- **Step:** review (08-40, round 1)
- **Kind:** bug
- **Question or problem:** A melee warrior struck the air on his whole way to a zombie, from 12 u in `dev` and from 15 u in this phase, and paid stamina for it. With a knife he arrived with 58 of 100 stamina.
- **Options:** keep it as in `dev`; strike only within the reach of the weapon
- **Chosen:** Strike only within reach. He still turns to his target. The row of `WarriorAllocationTests` that expects a strike at 15 u changes, because it pinned the fault.
- **Follow-up:** warriors become a little stronger

## U-86: A changed offer of the rally waits while the player can see it
- **Step:** review (08-40, round 1)
- **Kind:** behavior
- **Question or problem:** After the offer of the rally changes, E does nothing for 1 s, so that nobody recalls a paid squad by accident (UA-11). This time ran on behind the map or an open panel. After closing it, the first E could recall a squad that another player had just paid.
- **Options:** keep it; count the second only while the prompt is on the screen
- **Chosen:** Count it only while the prompt is on the screen
- **Follow-up:** none

## U-87: A view of the host is a sign of life only after the end of a run
- **Step:** review (08-40, round 1)
- **Kind:** behavior
- **Question or problem:** U-72 lets an accepted view of the host keep a guest connected, because after a defeat the host sends no new world. The code did it also in a running run. A guest who gets views but no usable world would then keep a frozen picture without a message; in `dev` he is disconnected after 10 s.
- **Options:** leave it; count views only when the known run is over
- **Chosen:** Count views only when the known run is over. In a running run everything is as in `dev`.
- **Follow-up:** none

## U-88: Far zombies are heard again
- **Step:** review (08-40, round 1)
- **Kind:** bug
- **Question or problem:** Only characters within 28 u have a figure since 08-13, and the sound of a step came from the figure. Zombie steps can be heard up to 38 u, so a horde came in silence and its steps began suddenly at 28 u.
- **Options:** let the steps fade out before 28 u; compute the steps of farther characters without a figure
- **Chosen:** Compute the steps, and the landing after a jump, without a figure up to the distance where they can be heard. A test joins the two distances.
- **Follow-up:** listen once in 08-42

## U-89: The surfaces of the campaign follow the size of the window
- **Step:** review (08-40, round 1)
- **Kind:** behavior
- **Question or problem:** The map strip, the victory card, the defeat screen and the rally panel stand at fixed places of a 1280 x 720 picture. In a window of another shape they are not in the middle, and on a screen with 1920 x 1200 the strip covers the slots for hand, arrows and food.
- **Options:** keep the fixed places and write them down; use the size of the view, as the menus and the inventory do
- **Chosen:** Use the size of the view. Nothing changes at 16:9.
- **Follow-up:** look at one window with 16:10 in 08-42

## U-90: Two older faults of the core are repaired with the review
- **Step:** review (08-40, round 1)
- **Kind:** bug
- **Question or problem:** The review found two faults that are also in `dev`. (a) A changed guest client can aim a bow almost straight up; after that every step of the host fails, and the run stops for everybody. (b) A run in which the survivor of a guest died before the guest was ready cannot be loaded again. Nothing loads runs yet; Phase 9 will.
- **Options:** file them as issues; repair them here
- **Chosen:** Repair both here. (a) leaves a gap in a threat that this phase must close (T-08-103), and both are small.
- **Follow-up:** `dev` has both faults until this pull request is merged

## U-91: A changed save cannot use up the older counters either
- **Step:** review (08-40, round 1)
- **Kind:** scope
- **Question or problem:** Review round 1 made the loader refuse saved numbers of the campaign that leave no room for the next one. By reading, older counters of `dev` have the same gap, for example the last number of a loot place: after such a save every step would fail. Nothing loads runs yet; Phase 9 will.
- **Options:** file an issue for Phase 9; close the gap here with the same rule
- **Chosen:** Close it here, for every counter of a saved run in one place, when a test confirms the fault
- **Follow-up:** repaired with package 3 of the review

## U-92: Who holds a strike place, and who still strikes from further away
- **Step:** review (08-40, round 1)
- **Kind:** game rule
- **Question or problem:** The repair of the strike places and of the weapon reach left three small cases that U-74, U-83 and U-85 do not name. (a) A zombie without the stamina for a strike took a place and kept a ready zombie away. (b) A cornered civilian does not walk, so with the new reach rule it would only stand there until the zombie is close. (c) An arrow that leaves the explored ground and comes back over another explored area appears there as a new arrow and plays the sound of a bow.
- **Options:** (a) the tired zombie keeps a place; it holds none. (b) the civilian waits like a warrior; it strikes around itself as before. (c) mark such an arrow in the public data; accept the sound
- **Chosen:** (a) It holds none until it can strike again. (b) It strikes as before, within 12 u. (c) Accept the sound: it needs a gap between two explored areas, and a mark would tell that something is in the gap.
- **Follow-up:** none

## U-93: Two older camp tests read the portals from the camp itself
- **Step:** review (08-40, round 1)
- **Kind:** older test changed
- **Question or problem:** `CampSeamTests` and `CampTerritoryTests` of `dev` read the portals through a list that nobody shows any more, because the campaign has its own list that hides unexplored portals. The old list is dead code (R1-L10-04).
- **Options:** keep dead code for two tests; read the same values from the camp
- **Chosen:** Read them from the camp. Both checks stay: number, place and state of the portals.
- **Follow-up:** none

## U-94: A second click on New run cannot press a button of the start menu
- **Step:** review (08-40, round 1)
- **Kind:** screen behaviour
- **Question or problem:** After New run on the victory card or the defeat screen, the old session of a LAN host may need up to 1.5 s to close. The start menu shows in that time, and by reading its button Join LAN lies where New run was. A double click could open the LAN page, and the new run would never start.
- **Options:** leave it; a new waiting text with closed buttons; closed buttons without a new text
- **Chosen:** While a chosen new run waits for the old session, the buttons of the start menu take no click and no key. No new text, because the wait is short. If the test shows that the fault cannot happen, nothing changes.
- **Follow-up:** repaired with package 4 of the review

## U-95: Two focus checks of the older camp driver get the normal limit
- **Step:** review (08-40, before round 2)
- **Kind:** older test changed
- **Question or problem:** `Contested_Run4GuestDraws_OldPassIsNowAFailure` in `camp-drivers.test.cjs` gives three checks 400 ms of real time. On a busy PC one of them missed it and the whole run of the tool tests was red, although nothing was wrong.
- **Options:** leave it and repeat red runs; a longer limit for all three; the normal limit only where a check ends as soon as the right picture comes
- **Chosen:** The two checks that wait for a right focus get the normal 12 s. They end at once when it comes, and they still compare the exact frame. The check that must never get a focus keeps 400 ms, because it always waits until its limit.
- **Follow-up:** none

## U-96: The campaign keeps its long secret instead of a short seed
- **Step:** review (08-40, round 2)
- **Kind:** hidden facts and saved format
- **Question or problem:** The secret of a run (U-82) has 128 bits, but the campaign cuts it down to a seed of 32 bits. A reviewer proved that a changed guest client can try all of them: from the look of 11 zombies it found the seed in 26 minutes and predicted type and gear of all 24 zombies of a later night.
- **Options:** accept the risk, because a guest is a friend in the same network; a longer seed; keep the whole secret and start each zombie from a real hash of secret, wave and place
- **Chosen:** The whole secret, with SHA-256 for the start of each zombie. One zombie then says nothing about another one. The saved campaign holds the secret instead of the number. The save version stays 1, because no released game has a campaign in its saves. Tests that name exact zombies or digests of this phase get new values, each with this entry.
- **Follow-up:** the seeds of the animals and of the next survivor are older and still have 32 bits. They come from the secret by another way, tell nothing about the zombies, and stay as they are.

## U-97: Arrows end for the viewer one unit before the border of the explored ground
- **Step:** review (08-40, round 2)
- **Kind:** hidden facts
- **Question or problem:** U-83 hides an arrow over unexplored ground. But the front of a hidden portal or zombie can stand in the last unit of explored ground. Then an arrow disappears in the air there, or an impact without a name is shown, and both say that something stands behind the border.
- **Options:** accept it, because the place is outside the picture; end every arrow 1 u before the border
- **Chosen:** An arrow and its impact are public only where the ground is explored 1 u further on both sides. An impact on a target that the viewer has in his world stays public. So every flight ends in the same way, with or without a hidden target.
- **Follow-up:** none

## U-98: The limit of the older counters does not judge the number of a guest
- **Step:** review (08-40, round 2)
- **Kind:** saved format
- **Question or problem:** U-91 refuses a save whose counters are above half of their range. One of them is the number of the last movement, and a guest chooses that number himself. A changed guest can make every save of the host unloadable.
- **Options:** refuse high numbers from the network; judge only the counters that the host counts himself
- **Chosen:** Judge only the row of the host's own player. A high number of a guest harms nobody but him.
- **Follow-up:** none

## U-99: The spectator card also follows the height of the window
- **Step:** review (08-40, round 2)
- **Kind:** screen behaviour
- **Question or problem:** The card of a spectator takes the height of the window only once. In a window that becomes lower it can stand partly below the edge. The code is older than this phase, but U-89 fixes exactly this for all surfaces of the campaign.
- **Options:** leave it to a later phase; repair it in the same way as the others
- **Chosen:** Repair it with the helper that the campaign surfaces use.
- **Follow-up:** look at it in the window run of 08-42

## U-100: The save of the campaign holds a hash of the secret and not the secret itself
- **Step:** review (08-40, package 8)
- **Kind:** hidden facts and saved format
- **Question or problem:** U-96 says that the campaign keeps the whole secret. The animals and the next survivor also follow from this secret.
- **Options:** save the secret itself; save its SHA-256 with a fixed name in front
- **Chosen:** The SHA-256, 64 digits. No bit of the draw is lost, every secret gets the same form, so the loader can check it, and a save does not hold the text from which the other draws come.
- **Follow-up:** the zombies of every wave are others than before. The table in `08-SCENARIOS.md` names the new ones. The window rows of plan 08-42 show whether each of them still has the zombies it needs.

## U-101: A guest's list of near things may name a corpse one message before the world shows it
- **Step:** review (08-40, package 9)
- **Kind:** test of hidden facts
- **Question or problem:** The search for hidden facts failed in two LAN rows. The host sends the list of near things and the world in two messages, so for one record the list can be newer and name a corpse that the world of the guest does not show yet.
- **Options:** send both in one message; let the test accept exactly this case
- **Chosen:** The test accepts it. The corpse is public at that moment, only its row is on the way. Only this list is excused, only while it is newer, and the first world of its revision must show the row; else the test fails.
- **Follow-up:** a reviewer of round 3 looks at this rule again

## U-102: A survivor who waits for missing gear keeps his worse gear; filed and not repaired here
- **Step:** review (08-40, round 3, lane L01)
- **Kind:** bug
- **Question or problem:** An archer without any arrow waits at the stash and never puts on the helmet that he carries. Section 7.2 wants better gear whenever it is safe. The rule is older than this phase and the same on `dev`.
- **Options:** repair it in this phase; file it as an issue
- **Chosen:** File it. No requirement of this phase depends on it, and a repair changes a duty of the camp that three rounds of review have just accepted.
- **Follow-up:** issue #50

## U-103: The map key joins the controls page, and dev is merged before the last review round
- **Step:** execute (08-41)
- **Kind:** scope
- **Question or problem:** Pull request #49 came into `dev` while the review ran. It makes the keys changeable, and section 17.10 says that the map key joins the controls page together with the map and that each text on the screen names the current key.
- **Options:** add the map key in this phase; leave it to a later task. Finish the review first and merge then; merge now and review the repairs and the merge together
- **Chosen:** The map gets its action in this phase, with M as the default, and all campaign texts that name E or M follow the player's keys. It works in the world and closes the open map, so it shares its button with no other action. Tests of `dev` that list all actions, count the fields or compare the whole hint line get this one action and this one hint. The merge comes before review round 4, so that one round reads the state that the last tests run on.
- **Follow-up:** none

## U-104: A key that works inside menus belongs to the open screen, also when the player gave it to an action
- **Step:** execute (08-40)
- **Kind:** UX
- **Question or problem:** The controls page allows Enter, Space, Tab and the arrow keys for Interact, Inventory and Map. Such a key then did its action inside our defeat screen and map, and the button with the focus never got it. Section 17.10 says that the keys inside menus cannot be changed. `dev` has the same fault in the camp window and the inventory.
- **Options:** forbid these keys on the controls page; repair only the new screens; one rule for all screens
- **Chosen:** One rule for all screens. While a screen is open these keys work the screen. The key of the map still closes the open map. For a player who watches others they press the button of his card. In the open world every key does its action as before. Forbidding the keys would take away a choice that pull request #49 gave on purpose. A text that says how to close a window names a key, never a mouse button, because mouse buttons do nothing while a window is open.
- **Follow-up:** none

## U-105: After round 5 a check reads one repair with everything it touches
- **Step:** execute (08-40)
- **Kind:** verification
- **Question or problem:** U-16 and plan 08-40 ask for another way of working when five rounds did not end the review. Rounds 1 to 5 found 94, 23, 8, 2 and 1 faults. The last two rounds found only small faults in the code that the round before had changed.
- **Options:** read the whole phase again in smaller lanes; read only the repair with every caller; stop and accept the open finding
- **Chosen:** Each later check reads one repair, every caller and reader of the touched members, and every order in which the changed states can follow each other. It goes on until a reviewer has no finding. The whole state is proved by the complete test selection, which runs after it. No finding stays open.
- **Follow-up:** none

## U-106: The card of a dead player never gives the focus to Respawn by itself
- **Step:** execute (08-40)
- **Kind:** UX
- **Question or problem:** The card gave its first focus to **Respawn** when that button was ready. With the new rule that a shown card always has the focus, this happens at more moments, for example when a menu closes or a teammate goes away. An Enter or Space pressed at that moment would take a new survivor by accident. No specification names the first focus.
- **Options:** keep Respawn as the first focus; start at Next teammate, or at the card itself when nobody can be followed
- **Chosen:** The focus starts at Next teammate, else at the card. Tab and each arrow key lead from the card to Respawn, so in rare cases a player presses one key more. `dev` started at Respawn when it was ready.
- **Follow-up:** none

## U-107: The rocks of a destroyed portal fade, and its stones stay
- **Step:** execute (08-42)
- **Kind:** behavior
- **Question or problem:** The window pictures showed a jump at the destruction: the grey rocks and all debris were gone from one picture to the next. The debris of a damaged portal hung from the ground line down into the earth. The clip and the ruin ended 10 px above the line, because every packed picture has two empty rows at its bottom.
- **Options:** keep the hard change; fade the rocks; also keep the debris as the foot of the ruin
- **Chosen:** The back and the front fade out over the first second of the clip, by the public time, so a late player sees the same. All 13 stones lie on the ground, spread over the foot, during the clip and beside the ruin for ever. They stay behind characters and block nobody. The loop, the clip and the ruin go down by the two empty rows and stand on the line. The authored rocks of a living portal stay where `map.json` has them; pull request #44 moves them down by the same two rows (-70 to -68), and `PortalStage.Rocks` follows then, because a test compares both.
- **Follow-up:** `PortalStage.Rocks` gets -68 when #44 and this branch meet

## U-108: The prompt of a rally shows only what is true and useful now
- **Step:** execute (08-42)
- **Kind:** behavior
- **Question or problem:** The window pictures showed "1 archers". While a squad came back, the prompt also showed the next portal and the planned squad, though nobody can be sent then. A guest still read "Squad sent to Portal 1 (left)." after the host had called that squad back.
- **Options:** keep the texts of the contract; give the numbers their own form for one, hide the plan during a return, and end a message with the state that it tells of
- **Chosen:** Both texts of the planned squad have a form for one archer; all other numbers keep their text. During a return the right column is empty, and the action line has the number on the way. The message of an accepted command goes with the first world that no longer agrees with it, also the one of a recall when everybody is home. The two seconds stay the longest time, and a refusal stays its six seconds.
- **Follow-up:** none

## U-109: The burst of a bloater flies up from its body, and acid keeps its colour at night
- **Step:** execute (08-42)
- **Kind:** behavior
- **Question or problem:** Six pieces flew evenly around a point at the feet, so half of them flew into the earth. At night the burst was nearly invisible: it faded from the first moment, and the night tint darkened its colour, while the flying spit beside it kept its own.
- **Options:** only raise the opacity; change the packed colour; take the acid out of the tint
- **Chosen:** The pieces start in the middle of the body and fly in a half circle to the sides and up. No picture reaches below the ground. The burst keeps the opacity of the pack for 400 of its 600 ms. A picture made from the recorded night showed that even full opacity stays too dark under the tint, so spit, splash, burst and stain all keep their packed colours at night, as the flying spit always did. The visible part of the stain ends on the ground line. It keeps its layer behind the corpses, because a layer between two parts of a corpse does not exist.
- **Follow-up:** none

## U-110: The clouds pass in front of the sun and the moon
- **Step:** execute (08-42)
- **Kind:** behavior
- **Question or problem:** The contract drew the sun and the moon in front of the clouds, and the window pictures showed a full moon on top of a cloud.
- **Options:** keep the order of the contract; put the clouds in front of both
- **Chosen:** The clouds are in front, as in a real sky. The sky colour stays behind everything, and the hills and forests stay in front. The line of the contract names this decision. Everything keeps the tint of the hour.
- **Follow-up:** none

## U-111: A member of a returning squad who is inside the border counts as stationed
- **Step:** execute (08-42)
- **Kind:** rule
- **Question or problem:** The specification names a stationed and a ready count, but not who is in them while a squad returns. Six of eight recalled warriors were back inside the border and stood in no number: the prompt showed "Stationed 1 · Ready 0" and two on the way.
- **Options:** keep them uncounted until the order ends; count them as on the way; count them as stationed; count them as stationed and ready
- **Chosen:** They count as stationed from the moment they are inside the border and not in a fight. So stationed, out and on the way are always the whole side. They are not ready: D-06 says that the squad counts as being in an assault until everybody is back, and none of them can join a squad before. Only the number of the prompt changes. The sharing between the sides, the planned squad and the block of a second squad stay as they were, and nothing in a save changes.
- **Follow-up:** none

## U-112: Older small faults in the window pictures become issues
- **Step:** execute (08-42)
- **Kind:** bug
- **Question or problem:** The pictures of the window runs showed older small faults that `dev` has too: fleeing animals collapse onto one point; the LAN page says "below" for a field that is above; the transfer notice shows an internal ID; health and stamina have decimals; the deer is partly transparent.
- **Options:** repair them here, or file them
- **Chosen:** File them, because they are older than the phase and no requirement depends on them.
- **Follow-up:** issues #52 and #53

## U-113: The loop of a portal follows its rocks, and a ruin lies behind what a player can use
- **Step:** execute (08-42)
- **Kind:** behavior
- **Question or problem:** U-107 put the loop on the ground line with the clip and the ruin, while the authored rocks stay two rows higher until pull request #44. A purple strip showed under every living portal. The stones of a ruin lay in front of animals and carcasses, so a carcass there was hidden for ever.
- **Options:** move the rocks now, or let the loop follow them; raise the animals and carcasses, or lower the ruin and its stones
- **Chosen:** The loop ends where the rocks end, so both move together when `PortalStage.Rocks` gets -68. A ruin and its stones have the layer of the ground, behind animals, carcasses and plants. During the clip the stones stay in front. A stain and a ruin share the layer, so either may lie over the other. The rest of U-107 stays.
- **Follow-up:** none

## U-114: Camp, portals and ruins get a cream line on both maps
- **Step:** execute (08-42)
- **Kind:** UI
- **Question or problem:** The contract asks for a contrast of 3.0 for markers on the terrain. It was calculated only for the cream markers. The dark body of the camp, portal and ruin pictures reaches 1.65 on explored ground, and their brightest large part 2.80. On the strip a ruin was only a smudge.
- **Options:** a cream line around each picture; a dark plate behind each picture, as the player tokens have
- **Chosen:** The line. It has the colour of walls and towers, 3.97 on explored ground and 6.54 on the dark body. On a plate the dark body would reach only 2.03, and the marker would look like a player token. The line is one authored pixel thick: 1 px on the strip, 2 px on the large map and in its legend. It follows the picture above, below, left and right, without the corners, so the broken top of a ruin stays visible. The game makes it once from the packed picture, so there is no new picture file. Markers still do not overlap. The judge of the window pictures (U-58) looks for the line on its own.
- **Follow-up:** none

## Decision of the creator, 2026-12-26: a short rerun after the last repairs

This is not a decision of an agent. After package 22 the creator said in the chat: only the failed tests run again after the repairs, not the full run, because it takes too long. For this phase that goes before step 8 of [local-testing](../../../docs/workflow/local-testing.md) and before the last part of AC-57. The rows of the repaired places run again; every other row keeps its newest pass. [08-RENDERED-EVIDENCE](08-RENDERED-EVIDENCE.md) says on which commit each row passed last.

## U-115: The checks for a person wait for the creator
- **Step:** verification
- **Kind:** verification
- **Question or problem:** The verification of the phase ends with `human_needed`. No criterion failed, but the look, the sounds and the pace need a person, and the selected row `verification.rules` has no complete run.
- **Options:** wait for the creator; defer the checks and go on to the phase end
- **Chosen:** Defer them, as the rule for unattended runs says. The state is `verification_deferred_human` in the table "Deferred Verification" of STATE.md, and the verification is not set to passed. The state of the pull request was put to the creator, see the next section.
- **Follow-up:** deferred; resume with `/gsd-verify-work 8`

## Decision of the creator, 2026-12-26: ready without `verification.rules`

This is not a decision of an agent. The question named the facts: the row `verification.rules` (about 80 minutes) never ran completely in this phase, and nobody has judged the look, the sounds and the pace yet. By the [rule for the phase end](../../../docs/workflow/unattended-decisions.md#phase-end) the pull request would stay a draft. The creator answered in the chat: mark it ready, without this run, once the hosted checks are green. So the pull request becomes ready for review as an approved exception. This gives the row no pass and does not close AC-57 or the checks for a person. The merge stays with the creator.

## Decision of the creator, 2026-12-27: Phase 8 is finished

This is not a decision of an agent. After the merge of pull request #37 the open points were named again: the creator's own check of the look, the sounds and the pace, and the row `verification.rules`. The creator answered in the chat: "all good - just mark finished and close phase 8". So U-115 is closed, and the phase is complete.

- **The checks for a person** are accepted as a whole. The creator gave no answer for each point, so the record does not claim that every sound was heard or every window shape was tried.
- **`verification.rules`** has a result by now, from another task. Pull request #44 ran it completely on the game merged with Phase 8: 363 of its 365 inner checks passed at once, and the two others passed when they ran again ([final pass of 261223-m4l](../../quick/261223-m4l-camp-buildings/261223-m4l-38c-SUMMARY.md)). One of the two was a fault of this phase: spaces at the end of ten lines in `tests/scenarios/campaign-window/draws.json`, a file for tests only. Pull request #44 removed them. The game was not affected.
