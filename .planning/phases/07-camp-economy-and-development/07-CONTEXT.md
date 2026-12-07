# Phase 7 — Camp economy and development context

**Gathered** 2026-11-18 (Europe/Paris)

**Status** Ready for planning. Phase 6 implementation is required before Phase 7 implementation.

<domain>
## Phase Boundary

Deliver a working solo and LAN camp on both sides of the main building. Players recruit survivors, assign roles, sell stored food, and pay for development from carried money. NPCs gather, hunt, haul, and perform shared work as territory, danger, and time change. This discussion settles how players navigate, give those orders, and see the results.

</domain>

<spec_lock>
## Requirements (locked via SPEC.md)

**25 requirements are locked, including the 22 requirements assigned to Phase 7.** Read [07-SPEC.md](07-SPEC.md) before research, planning, or implementation. It defines the complete requirements, constraints, acceptance checks, and source scenario boundaries.

**In scope**

- A playable working camp on both sides, authored work, food and wildlife areas, and representative active and destroyed portal barriers.
- Authoritative day and night transitions, finite resources, once-per-day events, and live camp borders with refuge fallback before dependent jobs.
- The 22 requirements assigned to Phase 7: WORLD-05, ECON-01–05, NPC-01–08, and BUILD-01–08.
- Physical payments, food sales, recruitment limits, autonomous roles, equipment, food and ammunition, safety, hauling, and shared paid work.
- Three tiers for the main building, walls, and towers. Damageable frames, full-health build, rebuild and upgrade completion, and one flat-fee repair order to full health.
- Basic nearest-wall or refuge guarding and structural tower attacks using the shared combat and item rules.
- Working camp panels, produced art and sound, feature configuration, coherent snapshots, and repeatable scenarios with solo, host, and guest evidence.

**Out of scope**

- Phase 8 owns the full six-portal map and campaign, shared exploration and minimap, the full zombie roster and scheduled waves, full warrior allocation and rally/recall, and campaign outcomes.
- Phase 9 owns full saves and player-facing load, reconnection, late join, and complete changed-configuration behavior. Phase 12 owns stash and inventory filtering.
- The specification excludes direct NPC task and target commands, new economy systems such as crafting and equipment shops, alternate repair billing, and runtime dependence on recovered source folders.
- Hosted and release procedures own physical mixed-OS LAN, supported-display, hardware, endurance, release balance, and other distinct evidence.

</spec_lock>

<decisions>
## Implementation Decisions

### Main-building navigation

- **D-01:** Use one tabbed camp window with **Stash**, **People**, **Food sales**, and **Main building**. Open on Stash every time. The Stash tab incorporates the Phase 6 equipment, carried storage, and shared stash workspace with its existing paging, item access, and transfer rules.
- **D-02:** Make the camp window almost full screen and semi-transparent. Carry forward the wooden frames and dark interiors. Keep the active world and warning cues visible. Each selected tab gets the entire workspace, so the equipment and storage grids appear only on Stash.
- **D-03:** Use the inventory input rules for all camp tabs. Block movement, attacks, quick-food keys, and world clicks while the window is open. Time, work, and threats continue, and Escape handles the active panel before the run menu.
- **D-04:** Leaving Stash closes open bag windows and remembers their positions for this session. Returning to the tab leaves them closed until manually reopened. Apply normal inventory cancellation and access rules to any unfinished interaction.
- **D-05:** Keep the camp window open on nonlethal damage and show the damage cues over it. Death or loss of main-building access closes the window.

### People and role assignment

- **D-06:** Use one scrollable roster grouped by current job, with a heading and count for each role. Include the survivor's current job and activity, including equipment waiting.
- **D-07:** Keep the roster visible while the selected survivor's status, role choices, prices, and gear requirements appear to its right.
- **D-08:** For a survivor who is away or under player control, show the job choices disabled with the specific reason. Keep prices and gear requirements visible and update availability as the survivor's state changes.
- **D-09:** Put **Buy recruit**, its carried-money price, and both the fireside and total population counts in a fixed header above the roster. Keep these visible while scrolling or inspecting a survivor. Show which limit or other eligibility rule is blocking recruitment.

### Purchases and food sales

- **D-10:** Let players type an exact whole-number sale quantity or adjust it with +/−. **Max** selects the current available quantity of the chosen food.
- **D-11:** Show current stash stock, selected quantity, unit price, total proceeds, and resulting stash money before **Sell**. The button submits the visible quote directly, including a quantity selected with Max.
- **D-12:** Submit recruitment, paid role changes, clearing, construction, upgrades, repairs, and rebuilding directly from their explicitly priced buttons. The visible price and action are the purchase step. Use the existing current-state eligibility and no-charge rules.
- **D-13:** Refresh the food-sale view and quote as current stock and prices arrive. If the available stock falls below the selected amount before Sell is pressed, reduce the amount to the available stock and update the displayed proceeds. At zero stock, the sale action is unavailable. A sale still needs an explicit Sell click.
- **D-14:** Evaluate the submitted sale against the quantity and price shown when the player pressed Sell. When the host rejects a changed quote or otherwise stale action, show the current values and explain the rejection. Preserve food and money on the rejected request and require a new click for any revised sale.

### Work and safety feedback

- **D-15:** As a player approaches a site with a paid order, show a small work bar or waiting marker in the world. The site panel shows the full paid progress and current state.
- **D-16:** Mark the nearby repair bar as paid repair and show current health against full health. The bar can move down after further damage during the paid order and back up as workers restore health.
- **D-17:** When a nearby civilian stops work because of danger or nightfall, show a brief marker identifying that cause, then let the retreat animation carry the action. Keep the current activity and reason in the People tab.
- **D-18:** Keep the nearby site waiting marker compact. Put the specific waiting reason in the site panel, such as no eligible worker, danger, or nightfall.

### Planning discretion

Research and planning can choose exact panel dimensions, responsive layout and scroll behavior, roster ordering within each role, cue range and duration, marker art, short labels, and display precision. Preserve the selected transitions, visibility, interaction, and live-update behavior. Use authoritative committed state for costs, ownership, progress, and feedback. Existing architecture, content identities, and verification procedures apply.

</decisions>

<canonical_refs>
### Creator decisions after the predecessor delivery (2026-11-30)

- **D-19:** The 2026-11-18 Phase 7 plans are superseded. Phase 7 is replanned against the delivered Phase 5 runner and catalog and the delivered Phase 6 code, with the 56 findings in [07-REVIEWS.md](07-REVIEWS.md) as binding input. D-01 to D-18 and the 07-SPEC.md requirements, acceptance checks and edges stay locked. The research and pattern map are refreshed first; where this file's code insights below disagree with the delivered code, the delivered code and the refreshed research govern.
- **D-20:** The 12 release-acceptance rows that the shared catalog assigns to Phase 7 are carried by Phase 10 release acceptance with no Phase 7 credit; their catalog owner stays 7. This follows the Phase 6 precedent D-50.
- **D-21:** The UI contract [07-UI-SPEC.md](07-UI-SPEC.md) records creator decisions UA-1 to UA-13. UA-1 is rejected: the HUD action row stays visible and usable while the camp window or a site panel is open, so the camp window uses the delivered Phase 6 workspace frame. UA-2 to UA-13 are accepted as written.

- **D-22:** Survivors are named `Survivor {ordinal}`, derived deterministically from the stable survivor ID, wherever Phase 7 shows a name (People roster, site and work feedback). Authored names may come later.
- **D-23:** All Phase 7 player-facing copy goes through the TXT-01 text catalog in this phase, not hard-coded English. Phase 7 accepts the asset binding chain and the reselected asset test rows this brings.
- **D-24:** The six Phase 4 handoff rows `UIH.UI-FORMS-CONTROLS.*` assigned to Phase 7 are verified in the developer inspection hub, as Phase 6 verified its handoff rows. The production camp screens are verified by Phase 7's own scenarios.

- **D-25 (creator, 2026-12-02):** Idle, unassigned, uncontrolled living survivors walk to the fire and wait there (within the 4 u main-building/fire area), so they can be given a job. This covers the opening survivors, workers whose paid work ended, and survivors released from control. It reverses 07-22 planning decision 3 (idle survivors that never worked stayed where they stood). Found by the 07-27 headless roles scenario.

- **D-26 (creator, 2026-12-02):** Idle unassigned survivors waiting at the fire take no automatic stash upkeep: no equipment acquisition or upgrades and no food or arrow restocking. They still eat when hurt below the eating threshold. Stash gear and food stay for the player and for working NPCs. This bounds D-25, whose walk to the fire would otherwise drain the opening stash within about 30 s.

- **D-27 (creator, 2026-12-02):** Phase 7 tests two players only (host plus one guest). Four-player tests (three-guest convergence, four-participant races and the planned four-player scenario variants) are tested in Phase 10, with no Phase 7 credit.
  - *Corrected by D-45 (2026-12-07):* these four-player tests belong to Phase 11, not Phase 10. The two-player rule for Phase 7 and "no Phase 7 credit" stand.

- **D-28 (creator, 2026-12-02; 07-29 round 1, lane C1 question 1):** The People roster keeps text (ordinal string) name order, as UA-8 reads it; "Survivor 10" before "Survivor 2" is accepted. No change.

- **D-29 (creator, 2026-12-02; 07-29 round 1, lane C2 question 1):** When a survivor's controller dies, the camp window and the site panel close silently. This supersedes the 07-UI-SPEC access-closed copy on death; the access-closed copy stays for every other loss of access.

- **D-30 (creator, 2026-12-02; 07-29 round 1, lane C2 question 3):** Pressing E at the main building before this epoch's first camp scope arrives opens the camp window in its opening state, never the Phase 6 nearby workspace.

- **D-31 (creator, 2026-12-02; 07-29 round 1, lane C1 question 2):** A completed repair plays the same completion sound as other finished paid work. No change.

- **D-32 (creator, 2026-12-03; 07-31 Run 1, F14 to F17):** The equipment-slot labels' rects (for example `Right hand`, 88 × 235 inside a 60 px slot) are a driver issue, not a product issue. The action-row coverage check judges each control's drawn or clipped extent, including scroll-container clipping of the roster rows, instead of its full rect. It stays strict: a control that really draws over the action row still fails, and a test proves it.

- **D-33 (creator, 2026-12-03; 07-31 Run 1, F25):** `network.idle-poll` starts its 2 s idle window at the host's first full frame after Host ready, not at the ready frame. The one-time cost of that first frame (measured 315–323 ms in Run 1 and diagnostic run 4b4a559a, from Phase 7's first world projection) is recorded as evidence in the case result, not judged as a failure. The 250 ms gap limit is unchanged, and no product change is made. The driver and its test prove that a stall after the first frame still fails.

- **D-34 (creator, 2026-12-03; 07-31 Run 1, F29, F30 and `state.uncontrolled`):** The compile proofs that hit the 45 s child limit in Run 1 get a per-case `childTimeoutMs` of 75 000 (about 1.5 × the measured 49.4–49.5 s on an idle machine). This covers every `CHILD_TIMEOUT` case of `verification.rules` (F29), of `verification.graph` (F30) and `state.uncontrolled`, and nothing else; the 45 s default stays for every other case. Staged children follow the same rule: the two staged cases among them (`ac-08.complete`, `rules.godot-companion-negative`) run each child at the case's 75 000, `callerPlan` pins a caller's `childMs` to that value instead of a fixed 45 000, and a caller's `overallMs` follows its `childMs`. Every other staged case keeps 45 s children, and a test proves it.

- **D-35 (creator, 2026-12-03; 07-31 Run 2, F43):** `gameplay-checks.core.permissions` gets a per-case child limit of 75 000 ms, the same treatment as D-34: its stage `foundation-boundary-reproduction-changed` took 45.25 s against the 45 s limit. Each of its staged children runs at 75 s (its Windows fixed-replay stage `foundation-origin-fixed` stays at 90 s), `callerPlan` pins its `callerStages.childMs` to 75 000, and its `overallMs` follows that `childMs`. Every case not covered by D-34 or D-35 keeps 45 s, and the proof that pinned `core.permissions` at 45 s now pins it at 75 s and the rest at 45 s.
  - *Suite limit (repair-6 review repair6R-IN-02, 2026-12-03):* `core.permissions`' total budget under D-35 (setup 60 000 ms plus `overallMs` 5 796 000 ms, 97.6 min) exceeds the fixed 70 min `gameplay-checks` child limit of game-tests, so a slow run would end as a suite timeout before `CALLER_AGGREGATE_DEADLINE` names the case. The game-tests child limit for `gameplay-checks` is now derived, not chosen: the sum of the selected cases' own deadlines (a staged case's `setupMs + overallMs`, a plain C# case's 180 000 ms command limit, a rendered case 0) plus a 5 min start margin, and never below the 70 min base. The full headless batch is 60 000 + 5 796 000 + 6 × 180 000 + 300 000 = 7 236 000 ms (120.6 min); a batch without `core.permissions` and the rendered batch keep 70 min. `ChildLimit_GameplayChecks_CoversSelectedCaseDeadlines` (game-tests runner tests) pins it.

- **D-36 (creator, 2026-12-03; 07-31 Run 2, F38):** F38 is a driver artifact, not a game defect. One 180 s `fixture-step` integrates a survivor's walk once, in one direction, for the whole step (07-RESEARCH.md Pitfall 4): the night case's far steps after the hunter job carried the walking hunter to X 98 808, then to −99 000, where it idles out of its hunting range. The driver is fixed (option B): in `phase07.solo.night` the far steps into the evening come before the hunter job, while every ordinary survivor rests at the fire (Idle, at the main building, not walking). From the job on, time moves only by real time and steps of at most 1 000 ms. The job is timed so that nightfall comes while the hunter is outside the camp on its first trip (Run 2: the hunter left the refuge distance about 7 s after the job, frames at Elapsed 10 012; its return inside about 32 s after the job is extrapolated from its 3 u/s walk, not observed, because a far step carried it away first). A step longer than 1 000 ms while an ordinary survivor does not rest is rejected before it is issued, and a driver test proves it. The specification has no rule that brings an idle specialist back when it stands outside its work range; that gap is recorded in the evidence and not changed in Phase 7.
  - *Backlog (D-46, 2026-12-07):* the gap goes to ROADMAP backlog Phase 999.5.

- **D-37 (creator, 2026-12-04; 07-31 repair-13 review, repair13R-IN-03):** In a contested sale or site order, the loser acting on a stale view and the server denying it (the D-14 rejection) is accepted with headless and Tier 1 evidence only. This covers the 07-UI-SPEC "Stale sale" error state (`camp.food.stale` and its fit), the OrderInProgress denial line and the AU-25 denial sound. The evidence is `phase07.headless.lan.races` and `orders` with wire requests, plus the Tier 1 copy, panel and cue tests. No rendered evidence is required, because no rendered case can produce a stale request without a timing race: a client enables Sell or Build only while its view shows the quote Accepted, and the winner's commit reaches the loser's view within about a frame. No DEBUG fixture that holds guest requests and no harness that freezes the host process is added. The rendered contest (`phase07.lan.sales`, `phase07.lan.sites`) keeps crediting D-12 and the AC-07 corrected view only.

- **D-38 (creator, 2026-12-04; 07-31 Run 5, F55):** Fix the game. While the camp window or a site panel is open, the HUD's disabled **Open inventory** button is not a keyboard focus stop, so Tab past the panel's last control wraps back to its first focus stop (the camp tabs, or **Close site**), Shift+Tab from the first focus stop wraps to the last control, and keyboard focus is never lost. The button keeps its delivered disable, tooltip and accessible description, and it regains its delivered focus behaviour when the panel closes. The Phase 6 own-inventory workspace is not changed. The `phase07.solo.people` driver expects the wrap and fails at once if the HUD button takes focus while the camp window is open.
- **D-39 (creator, 2026-12-04; 07-31 Run 5 desktop):** MSI Afterburner and RTSS may keep running during the full phase-end run. Run 5's captures show no overlay; the evidence records that they run.
- **D-40 (creator, 2026-12-04; 07-31 Run 6, F57):** Fix the test now, not the hub. The two UIH reach rows (`asset-pipeline.UIH.UI-FORMS-CONTROLS.overflow` and `long-text`) scroll the Settings form with the mouse wheel over the visible form, as a player does and as the 04-SCENARIOS procedure allows ("physical keyboard or mouse"), instead of clicking the Settings Viewport's vertical bar, which the library scroll's own bar covers at the library's horizontal end. The wheel is real OS-level input, sent like the driver's other input. Keyboard Tab focus is the fallback only if the wheel proves unreliable there. The step still proves its target is reachable and visible: overflow's last diagnostic and long-text's last control, **Return**, must be shown whole. A wheel notch that moves nothing fails at once with its own code instead of waiting for the deadline. The other callers of the shared scroll helpers keep their behaviour. A failed reveal records the scrollbar and clip rects it leaves. Window-free driver tests replay the Run 6 geometry; they fail on the old step and pass on the new one.
  - *Backlog, not Phase 7:* fix the hub layout so the Settings Viewport's own scrollbar is visible and can be clicked with the mouse, by insetting or shrinking the Settings panel inside the library surface (`IdentityKit`, `SessionLayouts.ProjectSettings`). This is recorded as ROADMAP backlog Phase 999.3, with the F57 evidence and the Run 6 report `5e2d7510-a61e-4ce6-b6c5-d743b12bfeff`. It is not implemented in Phase 7. *Withdrawn by D-41.*
  - *Note (repair round 11, D-41; cause corrected in repair round 12):* the reason given above, that the library scroll's own bar covers a shown Settings Viewport vertical bar at the library's horizontal end, was disproven by measurement. In the reach rows' Fit-to-window state the Viewport shows no scrollbar. The former step clicked the form's `LocalScroll` bar. Without the Canvas zoom (0.8444), `controlBounds` made that bar 704 px tall (bottom 1 118) where the hub draws it 594.5 px tall (bottom 1 007.2), so it seemed to run past the Viewport's clip at 1 014. The reveal then tried to page the Viewport through its hidden `_v_scroll`, which lies outside the Viewport's own clip, and paged the library to its end looking for it (07-RENDERED-EVIDENCE "Repair round 10" and "Repair round 12"; `.local/temp/phase07-review/repair-21/R.md` repair21R-IN-01; `.local/temp/phase07-review/repair-22/R.md` repair22R-WR-01). The driver did seek the Viewport's vertical bar; only the covered shown bar was disproven. The decision itself stands: the reach rows scroll the form with the wheel, and the wheel fix is kept as built.
- **D-41 (creator, 2026-12-04; 07-31 repair-21 review, F57):** F57 was a driver geometry error, not an unreachable scrollbar. The hub layout fix in D-40's backlog item is withdrawn. Backlog Phase 999.3 is rescoped to make the shared click helper's `controlBounds` (`scenarios.cjs`) account for ancestor scale, rotation and Canvas zoom. It affects `controlClick`/`clickPoint` (every `driver.click` in the Phase 6 and Phase 7 inspection recipes), `revealNested`, `clippingRects`, `ancestorBars`, `revealGeometry` and the wheel pan click. The defect is latent: no current click target lies under a scaled ancestor. Evidence: F57, the Run 6 report `5e2d7510-a61e-4ce6-b6c5-d743b12bfeff`, `.local/temp/phase07-review/repair-21/R.md` (repair21R-IN-01) and the headless probe in `.local/temp/phase07-review/repair-21/headless/`. D-40's wheel fix stays as is. It is not implemented in Phase 7.
  - *Widened (repair round 12, repair-22 review):* 999.3 also covers two further latent defects of the same shared click geometry, recorded and not fixed in Phase 7: `revealNested`'s `page` pages a container through its bar without checking that the bar is shown, as `ancestorBars` does (repair22R-WR-01); and `requireColumn` in `phase06-inspection.cjs` repeats the summed-position geometry with no ancestor scale, while `CharacterPreview` can zoom `Art` (repair22R-IN-01). Evidence: `.local/temp/phase07-review/repair-22/R.md`. The traced F57 mechanism behind D-41: `controlBounds` left out the Canvas zoom, so the form bar's bottom seemed to overrun the Settings Viewport's clip, and `revealNested` then sought the Viewport's hidden vertical bar, which no library offset shows, until the library reached its end. The bar's x placement, which the round-11 records named as the cause, does not cause the paging (see the D-40 note).
- **D-42 (creator, 2026-12-05; 07-31 Run 10, F60):** F60 is the known intermittent Godot .NET engine defect "Item preview managed handle failure" ([engine defects](../../../docs/workflow/engine-defects.md#item-preview-managed-handle-failure)), not a Phase 7 game defect: `InvalidOperationException: Handle is not initialized` from `ScriptManagerBridge.SwapGCHandleForType` inside `ResourceLoader.Load<Texture2D>` of the world atlas in `WorldPreview.Attach()`, a hub load site that the Phase 5 workaround did not cover. The creator chose option A: extend the workaround rather than only rerun. The inspection hub keeps the managed wrapper of every resource it loads alive for the whole hub session, following the existing pattern in which `InspectionRoot` owns the retention; the change touches only the wrappers' lifetime, not what is loaded or shown. Option B, recording F60 as the known defect and rerunning without a code change, was not chosen. The change is a reviewed game-code change in repair round 23, and the next step after its review is a focused attempt against Run 10's report.
  - *Note (repair round 24, repair-34 review):* "touches only the wrappers' lifetime" is incomplete. A held wrapper holds a native reference, so the native textures, themes and fonts the hub loads also stay loaded for the whole hub session. That is up to about 55 MiB of decoded image data in total if every atlas is visited, which is bounded (repair34R-IN-02). The hub scene already held the inspection theme and its 21.6 MiB `donor-kit.png` atlas before the change, so the change adds at most about 34 MiB (repair35R-IN-02). The creator accepted this residency in D-43; the round-24 wording "accepted for a developer hub" named no one and was corrected in repair round 25 (repair35R-IN-01). Strictly, `InspectionRoot` owns the session, and the process-wide static `HubResources` holds the wrappers. The mechanism behind F60 remains a working diagnosis that was not traced, and whether the extension removes F60 is unproven (repair34R-WR-01). Evidence: `.local/temp/phase07-review/repair-34/R.md` and 07-RENDERED-EVIDENCE "Repair round 24". The decision itself stands.
- **D-43 (creator, 2026-12-05; 07-31 repair-35 review, repair35R-IN-01):** The creator accepts that the inspection hub keeps the resources it loads in memory while it is open, which is the residency of D-42's extended workaround. This adds up to about 34 MiB over the behaviour before D-42. The figure counts decoded image data only (RGBA8 from the PNG headers); mipmaps, driver overhead and CPU-side copies are not counted, because no `.import` file is tracked to confirm the import settings. About 55 MiB remains the ceiling for total residency, since the hub scene already held the inspection theme and its 21.6 MiB `donor-kit.png` atlas (repair35R-IN-02). The hub releases the memory when it closes, and gameplay is unaffected: no player path hosts the hub, and outside a hub session `HubResources.Keep` holds nothing. The known limits of the hub session in [engine defects](../../../docs/workflow/engine-defects.md#item-preview-managed-handle-failure), none of which a current path reaches, are the exceptions. Evidence: `.local/temp/phase07-review/repair-35/R.md` and 07-RENDERED-EVIDENCE "Repair round 25".
  - *Note (2026-12-05, repair round 26, repair-36 review):* "no `.import` file is tracked" is too broad: `src/godot-game/game/icon.svg.import` is tracked. No `.import` file is tracked for the PNGs, so their mipmap setting is unconfirmed; the figures are unchanged (repair36R-IN-01). The decision itself stands.
- **D-44 (creator, 2026-12-05; 07-31 Run 12, F61):** F61 is fixed with a per-file limit (option B). `RegisterValidator.Read` keeps its general 4 000 000-byte JSON limit for every file, and only `docs/code/engine-generated-spans.json`, matched by its exact repository path, gets a larger, documented limit of 8 000 000 bytes. The spans registry passed the general limit at 4 100 222 bytes because repair round 23's rebind added six `currentProducerReplay.sourceSnapshots`, which hold the full text of each changed producer source, so the file grows with every game-source change. Option C, shrinking the file by storing hashes or compressed text instead of the full snapshots, goes to the ROADMAP backlog as Phase 999.4 and is not implemented in Phase 7. The fix is a reviewed verification-code change in repair round 28, with Tier 1 tests.
  - *Note (2026-12-06, repair round 29, repair-40 review):* "reviewed" was premature. D-44 was recorded in repair round 28, before any review; the fix was reviewed afterwards in repair-40, which found it correct and raised one warning and four info items (repair40R-IN-02). Repair round 29 fixed four of them in full and repair40R-IN-04 in the records only; the `SpansSizeLimit` doc comment that IN-04 targets is unchanged and left for backlog 999.4 (corrected in repair round 30, repair41R-IN-01). "Passed the general limit" means that the spans registry exceeded the 4 000 000-byte limit (went over it), not that a check passed. The snapshots do not hold plain text: each stores its source's full content base64-encoded (`contentBase64`, beside `path` and `sha256`), about 33 % larger than the text. Storing hashes would remove the growth, while compressed text would only slow it (repair40R-IN-03). Evidence: `.local/temp/phase07-review/repair-40/R.md` and 07-RENDERED-EVIDENCE "Repair round 29". The decision itself stands.

- **D-45 (creator, 2026-12-07; 07-VERIFICATION open item 1):** Correction of D-27's owner. The Phase 7 four-player tests belong to Phase 11, not Phase 10. D-27's rule that Phase 7 tests a host and one guest, and its "no Phase 7 credit", stand. Phase 11 owns:
  - the three planned rendered variants `phase07.lan.purchase.four-player`, `phase07.lan.sales.four-player` and `phase07.lan.sites.four-player`. Their catalog owner changes from 10 to 11, and their rationale cites D-27 and D-45;
  - the other D-27 hand-offs in 07-32-SUMMARY and 07-29-SUMMARY: B-18 guest convergence with three guests, the E164 races with four participants, the bystander-guest halves dropped from E004 and CampWire, and the C-10 per-frame cost with four peers.

  ROADMAP.md names them in Phase 11 success criterion 10. This restores the owner that 06-CONTEXT D-49 gave four-player rendered forms and that 07-28 planned (owner 11); 07-29 round 1 had moved the variants to owner 10 under D-27 (07-REVIEW.md, lane E question 3). No Phase 7 credit, selection or Run 13 result changes, because owners 10 and 11 are both outside owner 7: after the change, the 07-31 checks still print `FINAL_ACCEPTED 196 owner7=32`, `ALLOWANCES_OK 17` and `RECONCILED 47`.
- **D-46 (creator, 2026-12-07; 07-VERIFICATION open item 2):** The D-36 specification gap goes to ROADMAP backlog Phase 999.5 and is not changed in Phase 7. The gap: an idle specialist that stands outside its work range never walks home. Play can reach it, not only the driver: a hunter left outside a smaller hunting range after an outer wall falls and the border falls back would idle where it stands. The backlog item first decides the intended behaviour. It then adds a test that proves the night retreat (`RunCampPolicy.NightfallSlot`, which turns a civilian outside the interior at night to `Retreating` toward home) ends the stall from this exact state, and fixes the stall if it does not. The verifier's code reading suggests that nightfall ends it, but no test covers that recovery yet.

## Canonical References

Read the applicable references before planning or implementing. These are complete repository-relative paths.

### Scope and prerequisites

- `.planning/phases/07-camp-economy-and-development/07-SPEC.md` — Locked requirements, boundaries, and acceptance criteria. Read first.
- `.planning/ROADMAP.md` — Phase 7 delivery boundary, Phase 6 dependency, and later owners.
- `.planning/REQUIREMENTS.md` — Requirement ownership and source scenario crosswalk.
- `.planning/PROJECT.md` — Project scope and creator-approved amendments.
- `.planning/STATE.md` — Active implementation position and prerequisite status.
- `specs/0.1/initial-spec.md` — Camp, jobs, economy, buildings, time, interface and source acceptance rules.
- `specs/0.1/assets-and-resources.md` — Required art, sound, UI, and configuration resources and evidence.
- `.planning/phases/06-survivors-inventory-and-combat/06-SPEC.md` — Shared item ownership, access, combat, Respawn, and snapshot contracts.
- `.planning/phases/06-survivors-inventory-and-combat/06-CONTEXT.md` — Stash layout, paging, bag windows, input and damage cues, and authoritative failure feedback.
- `.planning/phases/04-asset-production/04-CONTEXT.md` — Pixel-art style, interface and sound treatment, and inspection scope.
- `.planning/phases/05-ci-and-repeatable-game-testing/05-CONTEXT.md` — Case selection, evidence, and scenario grouping.

### Architecture and workflow

- `docs/architecture/README.md` — Project boundaries and index of state and engine rules.
- `docs/architecture/decisions/0003-state-and-engine.md` — Authority, state reconstruction, and engine lifetimes.
- `docs/workflow/ai-collaboration.md` — Phase implementation branch and draft PR lifecycle, and verification policy.
- `docs/workflow/local-testing.md` — Whole-phase review before rendered checks, required case selection, and repair cycle.

### Existing code and resources

- `src/core/FoundationSession.cs` — Authoritative participant identity, movement, and immutable publication patterns.
- `src/godot-game/inspection/CampLayouts.cs` — Inspection compositions for people, sales, and sites.
- `src/godot-game/content/ui/camp-panels.json` — Camp appearance and example states for availability, price, stock, paid progress, and interruption.
- `src/godot-game/content/config/time.json` — Configured day/night lengths and ordered dawn events.

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets

- Reuse the Phase 4 UI theme, fonts, icons, and authored camp samples where they fit the approved layouts. The inspection People page already puts the roster beside role details. The sale examples show three food types, stock, quotes, and proceeds. Site examples cover health, tier, order state, and worker availability.
- The packaged main-building, defense, wildlife, and work presentations give the production state views a starting point. DT-02 provides the time and dawn data.

### Established Patterns

- The current foundation session owns participant movement and publishes one immutable view. Use the production Phase 6 inventory, combat, control and snapshot paths once available for Phase 7 integration.
- `CampLayouts` and `camp-panels.json` represent inspection samples. Use the approved production decisions for behavior where samples differ, including the sale sample's confirmation and site repair progress.

### Integration Points

- Share the Phase 6 stash workspace and access checks inside the Stash tab. Keep focus, selection, and open bag windows as view state and use ordinary inventory operations to move belongings.
- Feed People, Food sales, and site views from current authoritative state. Submit the displayed action from one intentional click and render corrected contents or reasons on rejection.
- Use actual paid order state and job transitions to drive the nearby bar, marker, and one-shot interruption cue. Keep detailed reasons in the corresponding panel and retain visible warnings while panels are open.

</code_context>

<specifics>
## Specific Ideas

- The creator's later choice to open on the Stash tab supersedes the earlier separate Open stash button and its close behavior.
- The sale example is seven selected berries and a stock update to four. Before the click, show four and its revised proceeds. If the clicked sale loses the race, show an error with the reason and the current quote.
- People and site panels carry the full explanations. The world shows short cues that let the player keep following the action.

</specifics>

<deferred>
## Deferred Ideas

No new backlog items came out of the discussion. Later-phase owners are listed in the specification boundary.

</deferred>

---

*Phase directory* `07-camp-economy-and-development`

*Context gathered* 2026-11-18 (Europe/Paris)
