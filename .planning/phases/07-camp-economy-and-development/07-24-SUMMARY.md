---
phase: 07-camp-economy-and-development
plan: "24"
subsystem: ui
tags: [csharp, godot, camp-window, site-panel, main-building, structures, orders, tier-1]
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-03 FoundationCampCopy; 07-05 Sites, Guards, CampEvents and the private camp scope; 07-13 camp window, layout helper, WorldHint(reach); 07-17 camp-build; 07-18 Submit, request tracker and FoundationCampRoster.SiteLabel; 07-20 and 07-21 upgrade, repair, rebuild and clear rows"
provides:
  - "Engine-free FoundationCampSites: Sites/Offers readers, InReach with the display-only frame rule, status lines, paid-work block, priced blocks, truthful empty state, request and event feedback, exact {Site, Price} order terms, UA-4 and main-tab geometry, CAMP_SITE_ROW / CAMP_SITE_SCOPE"
  - "FoundationCampInteraction site panel state: SiteRoute, DecideSite, ObserveSites, ShowSite, ChooseSite, ToggleSiteList, CloseSite, SiteStep, the shared Tab.Main tracker, site CaptureId / ReachId, Observation Site / SiteList / Reach"
  - "FoundationSitePanel: right-docked (808, 112, 448, 528) panel presenter"
  - "FoundationCampWindow.Main.cs: Main building tab presenter; FoundationCampWindow site routing, observation, closing and the formatted site hint"
affects: [07-25, 07-26, 07-27, 07-28, 07-30, 07-31]
actuals:
  tokens: 41800
  tasks: 4
  commits: 4
plan_head_before: 5dd6482c13acc01a59faed838dc4101ce5cea166
plan_head_after: 5bb02d7552eda7dead3f335612166a2dc237f4b8
tech-stack:
  added: []
  patterns:
    - "Structure-order view rules live in one engine-free model (FoundationCampSites) used by both the site panel and the Main building tab; the presenters only place what Build returns"
    - "The Main building tab and the site panel never coexist, so they share 07-18's one request tracker under Tab.Main"
    - "Observation members added after 07-18 use JsonIgnore WhenWritingNull, so the delivered campWindow JSON stays byte-identical when no site is open"
key-files:
  created:
    - src/godot-game/game/foundation/FoundationCampSites.cs
    - src/godot-game/game/foundation/FoundationSitePanel.cs
    - src/godot-game/game/foundation/FoundationCampWindow.Main.cs
    - src/godot-game/tests/verification/Phase07SitePanelTests.cs
  modified:
    - src/godot-game/game/foundation/FoundationCampInteraction.cs
    - src/godot-game/game/foundation/FoundationCampWindow.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
key-decisions:
  - "07-24: FoundationCoordinator.WorldHint is unchanged; 07-13 already let a non-null reach replace the stash sentence in both stash states"
  - "07-24: the site panel and the Main building tab share the Tab.Main request key; while the panel is open Accepts refuses every other tab"
  - "07-24: a Wall or Tower frame is in reach by the display-only 3 u frame rule (pinned to map-sites.json), so the panel opens and stays open on paid progress although a frame has no purchase row"
  - "07-24: Observation Site, SiteList and Reach are written only when set (JsonIgnore WhenWritingNull)"
patterns-established:
  - "07-25 hooks AU-26 at PlaceSiteOrder, PlaceMainOrder, ChooseSite, ToggleSiteList and CloseSite"
requirements-completed: []
coverage:
  - id: D1
    description: "Site reach, UA-3 E route and a real camp-build of the visible price through a solo coordinator, plus the panel's open, close, Escape, access, live-world and guest-build rules"
    requirement: "BUILD-02"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07SitePanelTests.cs#SiteTracer_TowerSite_BuildsVisibleOrderOnce (and the 6 other Task 1 facts)"
        status: pass
    human_judgment: false
  - id: D2
    description: "Status lines, paid work, flat-fee repair, every order status, terms, empty state, request and event feedback, copy, malformed wire, geometry and the production-start main building"
    requirement: "BUILD-05"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07SitePanelTests.cs (21/21 in class)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Site panel and Main building presenters in the native composition, single Submit and single camp-scope request"
    verification:
      - kind: integration
        ref: "basic.headless (18830d61, 4d6fd445), phase06.headless (9d21be56) 6/6, engine.source-policy 1/1, --pr (b765e931) 4/4"
        status: pass
    human_judgment: false
  - id: D4
    description: "Rendered layout at 1280x720 (panel frame with the action row uncovered, title ellipsis, selector, body scroll, Main columns, bars)"
    human_judgment: true
    rationale: "No game window may open before 07-31; the rendered checks are 07-28's (Contracts for later plans)"
duration: 52min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 24: Main Building Tab and Site Panels Summary

**Walls, towers and uncleared clearings now open a right-docked site panel with E, and the camp window's Main building tab is real. One engine-free `FoundationCampSites` model turns the public Sites, Guards and CampEvents rows and the private camp scope into tier and health lines, the paid-work block with workers and the waiting reason, one priced block per possible order with its explanation or specific reason, a truthful empty state and the feedback line. Every enabled block submits exactly `{"Site", "Price"}` through 07-18's single `Submit`. A real solo coordinator walks to left.tower.1, opens the panel and buys the 40-money frame once.**

## Performance

- **Duration:** about 52 min (22:33Z to 23:25Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 4 created, 5 modified (3263 insertions, 25 deletions)

## Accomplishments

- **Task 1, tracer (f6d98d3):**
  - Added `FoundationCampSites` (readers, `InReach`, `Build`, `Order`), linked it in the proof project and `FoundationLinkedSources.Paths`.
  - Extended `FoundationCampInteraction` with the site panel state and route.
  - Created `Phase07SitePanelTests` with 7 facts.
  - Tracer gate: the class was re-run after the commit and passed 7/7. `⚡ Tracer verified end-to-end — expanding`.
- **Task 2 (cc76a88):** range checks, the UIC-03 empty state, `CopyIds`, the geometry members and 12 more facts (19/19).
- **Task 3 (fae13eb):** `FoundationSitePanel`, the window's site routing, observation and closing, the formatted site hint, 7 presenter tuples, `SiteHint_*` and `SiteSource_*` (21/21).
- **Task 4 (5bb02d7):** `FoundationCampWindow.Main.cs`, the Main arm in `DrawContent` and `UpdateTab`, 6 presenter tuples.

## Delivered names

- **`FoundationCampSites`** (`game/foundation`, engine-free, linked):
  - Constants: `MaximumWorkers` (3), `HighestTier` (3), `FrameReachSubunits` (3000), `PanelWidth` (448), `RowCode` (`CAMP_SITE_ROW`) and `ScopeCode` (`CAMP_SITE_SCOPE`).
  - Static properties: `OrderKinds`, `CopyIds`, `SiteSelector`, `SiteFeedback`, `MainStatus`, `MainOrders`, `MainEmpty` and `MainFeedback`.
  - Static methods: `Sites(world)`, `Offers(readback, epoch)`, `InReach(readback, epoch, survivor)`, `Cleared(world, site)`, `MainId(world)`, `SiteFrame(bounds)`, `SiteHeader(frameWidth, closeWidth)`, `SiteBody(selector)`, `BlockTop(index)` and `Order(view, kind)`.
  - Instance: `Open(watermark)`, `Reset()`, `Dismiss()` and `Build(copy, readback, epoch, survivor, generation, site, result, inFlight, now)`.
  - Records: `Site`, `Offer`, `Work`, `Block` and `View`.
  - `Order` is static, so the presenters call `FoundationCampSites.Order(view:, kind:)`.
- **`FoundationCampInteraction`** additions:
  - `SiteRoute { None, Open, Consume, Close, Escape }`.
  - Constants: `SiteHintCopy`, `SiteCaptureCopy`, `SiteAccessCopy`, `SiteCloseCopy` and `OrderPendingCopy`.
  - State: `Sites`, `Site`, `SiteList` and `SitePending`.
  - Methods: `DecideSite`, `ObserveSites`, `ShowSite`, `ChooseSite`, `ToggleSiteList`, `CloseSite` and `SiteStep`.
  - `Accepts(Tab.Main)` holds while the panel is open, not pending and nothing is in flight; `Reset` also closes the site and clears `Sites`.
- **`FoundationSitePanel`**: `Open(Theme?)`, `Apply(View?, ImmutableArray<(string Id, string Label)>, bool, bool)`, `Close()` and `Dispose()`. Private: `Selector`, `Body`, `Line`, `Bar`, `OrderButton` and `Arrange`.
- **`FoundationCampWindow`** private members: `_site`, `_sites`, `_main`, `_siteView`, `_siteLabel`, `_mainControls`, `_mainView`, `ObserveSite`, `OpenSite`, `CloseSite`, `CloseFromSite`, `StepSite`, `ChooseSite`, `ToggleSiteList`, `PlaceSiteOrder`, `UpdateSite` and `SiteHint`.
  - Main partial: `DrawMain`, `UpdateMain`, `ApplyMainStatus`, `ApplyMainOrders`, `MainBar`, `FillBar`, `Optional`, `PlaceMainOrder` and `In`.
- **Final `_presenters` tuples** (each on its own line, `src/godot-game/game/foundation/<file>|KingdomZombies.Foundation.<type>|...`):
  - `FoundationSitePanel.cs`: `Open(Theme?)`, `Apply(View?,ImmutableArray<(string Id, string Label)>,bool,bool)`, `Selector(Controls,ImmutableArray<(string Id, string Label)>,bool,string?)`, `Line(Controls,string,string,int)`, `Bar(Controls,string,double,bool)`, `OrderButton(Controls,Block)` and `Arrange(Controls,List<Control>)`.
  - `FoundationCampWindow.Main.cs`: `DrawMain(Control)`, `ApplyMainStatus(MainControls,View?)`, `ApplyMainOrders(MainControls,View?)`, `MainBar(Control,string,Rect)`, `FillBar(ColorRect,double,bool)` and `Optional(MainControls,Label?,string,string?,Rect)`.
  - No new `FoundationCampWindow.cs` method calls Godot directly, so it gained no tuple. `_production` is unchanged.
- **Control paths:**
  - Site panel: `SitePanel/SitePanels/CloseSite`, `.../SiteTitle`, `.../SiteSelector`, `.../SiteChoices/Rows/SiteChoice_<id>`, `.../SiteBody/SiteColumn/` with `SiteTier`, `SiteState`, `SiteHealth`, `SiteHealthBar`, `SiteBenefit_<n>`, `WorkHeading`, `WorkLine`, `WorkBar`, `WorkWorkers`, `WorkWaiting`, `OrdersHeading`, `Order_<kind>`, `OrderNote_<kind>`, `OrdersEmpty` and `SitePending`, and `.../SiteFeedback`.
  - Main building tab, under `CampWindow/CampPanels/CampContent/`: `MainHeading`, `MainTier`, `MainHealth`, `MainHealthBar`, `MainBenefit_0..2`, `MainWorkHeading`, `MainWorkLine`, `MainWorkBar`, `MainWorkers`, `MainWaiting`, `MainOrdersHeading`, `MainOrder_<kind>`, `MainOrderNote_<kind>`, `MainOrdersEmpty` and `MainFeedback`.
- **frames.ndjson `campWindow`** adds `Site`, `SiteList` and `Reach` (public site IDs), written only when set. `Feedback` carries the site or Main FeedbackId (`camp.pending.order`, `camp.success.order`, `camp.error.not-completed`, `camp.success.tier`, `camp.success.repair`, `camp.error.destroyed`). No money or stock is recorded.

## Same-wave contracts at execution

- 07-20 and 07-21 had landed. Every delivered shape matched the confirmed contracts: all five request kinds take exactly `{"Site", "Price"}`, the tier-3 camp-upgrade row has `Price` null with `HighestTier`, a Destroyed Sites row reports its last completed tier, and frames carry no eligibility row.
- Clearing Sites rows may carry a null `OrderTier`, so the clearing work line no longer requires one (fixed in Task 2).
- `FoundationCoordinator.WorldHint` needed no change: 07-13 already replaces the stash sentence with a non-null reach in both stash states (proved by `SiteHint_HostAwayFromMain_ReplacesStashSentence`).

## Verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` | Task 1 / 2 / 3 / 4 | eab10153 / a9f4eabe / 2d39ddf5 / f76ce3f4 | PASS 1/1 each |
| `--filter-class *Phase07SitePanelTests` | Tasks 1, 2, 3, 4 | n/a | 7/7, 19/19, 21/21, 21/21; 0 failed, 0 skipped |
| `--filter-class *Phase07CampInteractionTests` | Tasks 1, 3 | n/a | 12/12 each |
| `--filter-class *Phase07CampTabTests` | Tasks 1, 3, 4 | n/a | 21/21 each |
| `--filter-class *SuppressionTests` | Task 1 | n/a | 2/3; the one failure is the known R-67.positive |
| `--filter-class *FoundationLanPermissionTests` | Task 3 | n/a | 6/6 |
| `verification/check.cjs --case engine.source-policy` | Task 3 / 4 | 3439853c / 052b967c | PASS 1/1 each |
| `node --test phase06-drivers.test.cjs` | Task 3 | n/a | 148/148 |
| `check.cjs --case basic.headless` | Task 3 / 4 | 18830d61 / 4d6fd445 | PASS 1/1 each |
| `check.cjs --group phase06.headless` | Task 4 | 9d21be56-1399-4afc-9782-4dc928ebcd75 | **PASS 6/6** (world, start, inventory, combat, lifecycle, lan-privacy) after the site route was added; no driver change needed |
| `workspace-cleanup.cjs` (dry run) | 5bb02d7 | n/a | 116.8 GiB free on the checkout drive, 12.5 GiB on the profile drive |
| `check.cjs --pr` | 5bb02d7552eda7dead3f335612166a2dc237f4b8 (clean) | b765e931-9b8c-4a3a-8730-c4c8329e28fd | **PASS 4/4**, `failures` empty: basic.strict-build, basic.repository, basic.pure (724 passed, 0 failed) and basic.headless |

- **Known, and not a `--pr` failure:** R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) still fails with the stale `phase1-baseline-mtp` hash signature, because the test-project links changed again. 07-30 rebinds it.
- **Not run:** no game window opened. No rendered group, rule suite, full census or binding chain ran.

**Reproduction** (from the worktree root, with `PHASE1_ROOT` set to it for the DLL):
- `node src/godot-game/tools/game-tests/check.cjs --pr`
- `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless`
- `node src/godot-game/tools/verification/check.cjs --case engine.source-policy`
- `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07SitePanelTests`

**Cleanup:** `workspace-cleanup.cjs --apply --path` deleted the `imported-game` payloads of 18830d61, 4d6fd445, 9d21be56 and b765e931. Every report, summary and frames file is kept until phase end. The strict-build and source-policy runs created no bulky payload.

## Cross-plan contracts (verbatim from the plan)

- **Requests.** camp-upgrade, camp-repair, camp-rebuild and camp-clear are each exactly `{"Site", "Price"}`, submitted with the eligibility row's Price. Tier-3 upgrade rows have a null Price. Used as written.
- **Destroyed Tier.** A destroyed site's public row reports its last completed tier, and the main building is never rebuilt. Used as written (Interpretation 3).
- **Clearing waiting reasons** are on the clearing Sites rows (07-21), and the model reads Waiting from any Sites row.
- **Row coverage.** Every row builder evaluates OutOfReach first. Unbuilt sites (camp-build), Completed structures (camp-upgrade, camp-repair), destroyed walls and towers (camp-rebuild) and uncleared clearings, including while ordered (camp-clear), therefore carry the reach signal. Frames carry none, which Interpretation 1 closes with the display-only frame rule. The orchestrator may prefer a 07-20 revision that emits a row for frames, and this plan stays correct either way.
- **Test classes.** This plan never edits Phase07OrderTests.cs, Phase07SafetyTests.cs, Phase07CampSeamTests.cs or Phase07CampWireTests.cs.

## Contracts for later plans (verbatim from the plan)

- **07-25 (world cues and audio).** Work bars and waiting markers read the same Sites rows (Order, WorkDone, WorkTotal, Health, Maximum, Workers, Waiting). Add AU-26 at `PlaceSiteOrder`, `PlaceMainOrder`, `ChooseSite`, `ToggleSiteList` and `CloseSite`, and AU-25 where a rejected Outcome is received (07-18's hook, once per Submission). AU-14 stays keyed on OrderAccepted and OrderCompleted CampEvents. This plan plays no sound.
- **07-26 (hardening).** Confirm the Destroyed-row Tier and the row coverage (Cross-plan contracts) against the delivered 07-17, 07-20 and 07-21 code. Confirm that the frame reach fallback agrees with `RunCampSites.InReach` at 3.000 and 3.001 u. The site panel adds no per-frame host cost beyond the 07-13 camp scope.
- **07-27 (headless scenarios).** Drive a `phase07.headless` site-panel row:
  - Walk to left.tower.1 (x within 3 u of -21), observe `campWindow.Reach`, press E and observe `campWindow.Site`. Activate `Order_camp-build` and observe `Feedback = camp.success.order` and the Frame row.
  - At x -23, observe both sites, the `SiteSelector` and `SiteChoice_<id>`.
  - Check the Escape order (list, then panel, then menu) and the access close after death.
  - After 07-20 and 07-21 land, buy a real upgrade, flat-fee repair under damage (fixture-structure-attack), rebuild and clearing, including the host and guest race on one site.
  - On the Main building tab, buy an upgrade with real money.
  Step at most 1 s around completions (Pitfall 4).
- **07-28 (rendered).** At 1280x720 on solo and on host plus one guest (D-49), check:
  - the site panel frame (808, 112, 448, 528) with the HUD action row visible and uncovered;
  - the Open inventory tooltip `Close the site first (I).`;
  - the hint `{site} in reach (E).` within its 97 px budget;
  - the long-title ellipsis and tooltip, the selector with two sites, and the body scroll;
  - the Main building tab columns, its bars and the truthful empty state at tier 3 and full health;
  - paid repair under damage falling and rising.

Implementation notes for those plans:
- A real test start with authored sites needs `Start(host: false, read: Phase06LoadTests.Resource)` (or `Room(read: ...)`); a plain `Start(host: false)` world has no Sites. Motion must be re-submitted every step while walking.
- The site title is `SiteTitle` under `SitePanels`; the camp-build button path is `SitePanel/SitePanels/SiteBody/SiteColumn/Order_camp-build`.

## Hand-offs (verbatim from the plan)

- **07-30 (bindings).** Every changed C# file needs `current-replay.cjs --write`. `FoundationRoot.cs` is untouched by this plan.
  - Changed here: `FoundationCampSites.cs`, `FoundationSitePanel.cs`, `FoundationCampWindow.Main.cs`, `Phase07SitePanelTests.cs` (new); `FoundationCampInteraction.cs`, `FoundationCampWindow.cs`, `EngineAccessPolicy.cs`, `FoundationLinkedSources.cs` and the proof project. R-67.positive needs the `phase1-baseline-mtp` rebind.
- **07-31 (phase end).** basic.headless and the six phase06.headless rows ran green here after the site route was added. No rendered group or rule suite ran.
- **Orchestrator (frame gap).** Committed 07-20 emits no eligibility row for frames. This plan covers it with the display-only frame reach rule (Interpretation 1). A 07-20 revision that adds a frame row is optional, not required.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Production-start test coordinators**
- **Found during:** Task 1.
- **Issue:** The plan's `Start(host: false)` "ordinary start" builds a world with no Sites, Defenses or main building, so no camp-build row ever appears.
- **Fix:** The tests start the authored camp with `Start(host: false, read: Phase06LoadTests.Resource)` and `Room(read: Phase06LoadTests.Resource)`, as the production composition does. Movement is re-submitted every 100 ms step. The guest's Frame row is read after one more 100 ms exchange (the public world publishes on its interval).
- **Commit:** f6d98d3.

**2. [Rule 2 - Correctness] Observation JSON stays delivered-compatible**
- **Found during:** Task 1.
- **Issue:** Adding `Site`, `SiteList` and `Reach` to the whole-record `campWindow` would change 07-18's exact JSON proof.
- **Fix:** The three members use `JsonIgnore(WhenWritingNull)`. `Reach` is null while no site is in reach and `SiteList` is null while the panel is closed. Phase07CampTabTests passes unchanged.
- **Commit:** f6d98d3.

**3. [Rule 1 - Bug] Clearing work line**
- **Found during:** Task 2.
- **Issue:** The work builder required an order tier for every order, so a clearing order (no tier) threw CAMP_SITE_ROW.
- **Fix:** Only Upgrade and Rebuild need `OrderTier`, which the row check enforces.
- **Commit:** cc76a88.

**4. [Scope] Test method split and names**
- **Found during:** Task 2.
- **Issue:** The 60-line body limit.
- **Fix:** `SiteOrders_*` is two facts (`RowStatus_ShowsPricedBlocksAndReasons`, `HighestTierAndTerms_SubmitOnlyVisibleRows`) and `SiteFeedback_*` is two (`Requests_FollowLifetimes`, `Events_FollowLifetimes`). All planned behaviors are covered; 12 facts match the Task 2 prefix gate.
- **Commit:** cc76a88.

**5. [Scope] Task 1 model scope and TDD shape**
- **Found during:** Task 1.
- **Issue:** CA1822 (an instance member that touches no instance state) is an error, and the feedback method needs the event state.
- **Fix:** The event feedback (`Notice`) landed in Task 1 with the request feedback. Each task's model and facts landed in one `feat` commit, not separate RED and GREEN commits; no MVP/TDD gate was active.
- **Commits:** f6d98d3, cc76a88.

**6. [Scope] Presenter tuples only for direct Godot calls**
- **Found during:** Tasks 3 and 4.
- **Fix:** As in 07-13 and 07-18, tuples were added only for methods that reference a Godot member: 7 for FoundationSitePanel, 6 for the Main partial and none for the new window methods (they call only the panel, the model and existing presenters). `Close()` and `Dispose()` of the panel reference no Godot member.
- **Commits:** fae13eb, 5bb02d7.

**7. [Note] Site body column width**
- **Found during:** Task 3.
- **Fix:** `SiteColumn` fills the 416 px body with horizontal scrolling disabled, instead of a fixed 416 px minimum, so a vertical scrollbar never adds a horizontal one.
- **Commit:** fae13eb.

**Total deviations:** 7, none of them architectural. **Impact:** none on the planned behavior. `FoundationCoordinator.cs` was listed but needed no change.

## Known Stubs

None. 07-13's Main building arm stub (WINDOWS.md entry 50) is now filled and marked fixed.

## Threat surface

- T-07-116 to T-07-120 are mitigated as planned:
  - Terms carry exactly the visible row's kind, site and price, only for an enabled block.
  - Reach comes only from the current epoch's camp scope; the frame rule offers no block.
  - The readers fail closed with CAMP_SITE_ROW and CAMP_SITE_SCOPE, and the window closes the panel with camp.error.unavailable.
  - One request is in flight per window; controls update in place.
  - The observation records IDs and copy IDs only.
- No new endpoint, file access or trust boundary was added.

## Self-Check: PASSED

- All four created files exist.
- Commits f6d98d3, cc76a88, fae13eb and 5bb02d7 are ancestors of HEAD.
- Every task's acceptance criteria were re-run, and all passed.
- `--pr` b765e931 passed 4/4 and phase06.headless 9d21be56 passed 6/6.
