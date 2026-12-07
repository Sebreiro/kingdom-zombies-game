---
phase: 07-camp-economy-and-development
plan: "18"
subsystem: ui
tags: [csharp, godot, camp-window, people, food-sales, request-tracker, tier-1]
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-03 FoundationCampCopy (TXT-01/TXT-02); 07-05 camp scope, People, Sites, Plants and CampEvents wire; 07-06 camp-sell; 07-07 camp-recruit, camp-role and their rows; 07-13 camp window, layout helper and Observation"
provides:
  - "Engine-free FoundationCampQuote: Food sales reader, fixed food table, UA-9 default, steps, Max, typed ASCII digits, live clamp, quote view and camp-sell terms"
  - "Engine-free FoundationCampRoster: People and event readers, job table, labels with ordinal suffix, grouping and order, activity and site labels, D-09 header, detail, highlights, recruit naming, camp-recruit and camp-role terms"
  - "FoundationCampInteraction request tracker (Terms, Submission, Outcome, InFlight, Track, Resolve, Result, Dismiss) with the in-flight Accepts gate and the extended Observation"
  - "FoundationCampWindow.Food.cs and FoundationCampWindow.People.cs presenters and the window's single Submit path"
  - "frames.ndjson campWindow is the whole Observation record (InFlight, Selected, Food, Quantity, Feedback added)"
affects: [07-24, 07-25, 07-26, 07-27, 07-28, 07-30, 07-31]
actuals:
  tokens: 50000
  tasks: 4
  commits: 4
plan_head_before: 784af3a8cb997e1ffa1619c01cea762e0bcf7046
plan_head_after: e71135b34c330173a4aa561287b7a355adc73615
tech-stack:
  added: []
  patterns:
    - "Tab state and rules live in engine-free models linked into the proof project (B-12); the Godot partials build persistent controls once per content build and apply the model's view in place"
    - "One Submit method is the only way from the camp window to SubmitRunAction; one request is in flight per window"
    - "A record serialized whole into frames.ndjson opts its internal members in with [JsonInclude]"
key-files:
  created:
    - src/godot-game/game/foundation/FoundationCampQuote.cs
    - src/godot-game/game/foundation/FoundationCampRoster.cs
    - src/godot-game/game/foundation/FoundationCampWindow.Food.cs
    - src/godot-game/game/foundation/FoundationCampWindow.People.cs
    - src/godot-game/tests/verification/Phase07CampTabTests.cs
  modified:
    - src/godot-game/game/foundation/FoundationCampInteraction.cs
    - src/godot-game/game/foundation/FoundationCampWindow.cs
    - src/godot-game/game/foundation/FoundationDiagnostics.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
key-decisions:
  - "07-18: the Food feedback slot shows the sale result first, then one state line; the clamp line is not repeated under the stale line, which already names the current stock"
  - "07-18: the People header reason shows the recruit result first and then the host's current status line, so a successful recruit that fills the fireside reads both"
  - "07-18: FoundationCampInteraction.Observation members carry [JsonInclude] so campWindow = camp serializes the internal record whole"
  - "07-18: the roster's job-button record is JobLine and FoundationCampRoster.Labels takes the copy, because a nested type cannot share the Job method's name and the suffix is the TXT-01 name-suffix row"
patterns-established:
  - "07-24 submits through FoundationCampWindow.Submit with FoundationCampInteraction.Terms and reuses FoundationCampRoster.SiteLabel; it adds its Main arm to DrawContent and UpdateTab"
requirements-completed: []
coverage:
  - id: D1
    description: "Food sales quote and the request tracker through a real coordinator: tracer Max sale, defaults, boundaries, typed validation, clamp, stale click, in-flight gate, guest sale, food table"
    requirement: "ECON-02"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampTabTests.cs#FoodTracer_MaxQuote_SellsVisibleTermsOnce (and the 8 other Task 1 facts)"
        status: pass
    human_judgment: false
  - id: D2
    description: "People roster model against real recruit and job commits, with E153 and E154"
    requirement: "NPC-01"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07CampTabTests.cs#Phase07_E153_EmptyTabsExplainAndStayLive, #Phase07_E154_UnicodeLabelsStayVerbatimAndOrdinal (21/21 in class)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Food sales and People presenters, single Submit path and campWindow observation in the native composition"
    verification:
      - kind: integration
        ref: "check.cjs --case basic.headless (9f778a85, d13f5edc), --group phase06.headless (be0c0b02) 6/6, engine.source-policy 1/1, --pr (811dd181) 4/4"
        status: pass
    human_judgment: false
  - id: D4
    description: "Rendered layout of both tabs at 1280x720 (header, roster, detail, food list, quote, ellipsis, highlight, overflow colour)"
    human_judgment: true
    rationale: "No game window may open before 07-31; the rendered checks are 07-28's (listed under Contracts for later plans)"
duration: 40min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 18: People and Food Sales Tabs Summary

**The camp window's People and Food sales tabs are now real. Two engine-free models own all tab state: `FoundationCampQuote` turns the private camp scope into a live, clamped sale quote with typed ASCII digits, and `FoundationCampRoster` turns the public People rows and the camp scope into the fixed recruit header, six job groups and the selected survivor's job buttons with live reasons. One request tracker refuses presses while a request is in flight and resolves host and guest results, and one `Submit` method is the only way to `SubmitRunAction`. Both edges E153 and E154 pass at Tier 1.**

## Performance

- **Duration:** about 40 min (18:52Z to 19:32Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 5 created, 6 modified (3788 insertions, 12 deletions)

## Accomplishments

- **Task 1, tracer (0bbedad):**
  - Added `FoundationCampQuote` and the request tracker in `FoundationCampInteraction`, linked the quote into the proof project and `FoundationLinkedSources.Paths`, and created `Phase07CampTabTests` (9 facts).
  - Tracer gate: the automated verify was re-run after the commit and passed. `⚡ Tracer verified end-to-end — expanding`.
- **Task 2 (0177056):**
  - Added `FoundationCampWindow.Food.cs`. In `FoundationCampWindow.cs`: `_quote`, `_readback`, `_epoch`, `Submit`, `Settle`, `Refresh`, `UpdateTab`, the Food arm, the LeaveField quantity restore and the quote reset on close and release.
  - Added 8 Food presenter tuples.
- **Task 3 (6e5025b):**
  - Added `FoundationCampRoster`, linked it, and added 12 facts, including `Phase07_E153_EmptyTabsExplainAndStayLive` and `Phase07_E154_UnicodeLabelsStayVerbatimAndOrdinal`.
  - The class now passes 21/21.
- **Task 4 (e71135b):**
  - Added `FoundationCampWindow.People.cs`.
  - In the window: `_roster`, the People arm, the recruit event watermark in `Submit`, the roster reset and the People observation.
  - frames.ndjson now records `campWindow = camp`.
  - Added 12 People presenter tuples.

## Delivered names

- **`FoundationCampQuote`:**
  - Static members: `MaximumDigits` (9), `SellKind`, `SellCopy`, `Foods` (IT-08 `IT_08_master`, IT-09 `IT_09_master`, IT-10 `IT_10_master`), `CopyIds` and `Read(readback, epoch)`.
  - Records: `Stock(StashMoney, Lines)`, `Line(Food, Stock, Price, Status)`, `FoodRow`, `Stepper(Text, Tooltip, Enabled)` and `View`.
  - State: `Food`, `Quantity`, `Text`, `LastValid`, `Invalid` and `Clamped`.
  - Methods: `Observe`, `Select`, `Decrease`, `Increase`, `Max`, `Type`, `Apply`, `Restore`, `Sold`, `Reset`, `Terms(stock)` and `Build(copy, stock, result, inFlight, now)`.
  - Error codes: `CAMP_QUOTE_SCOPE`, `CAMP_QUOTE_ROW` and `CAMP_QUOTE_RANGE`.
- **`FoundationCampRoster`:**
  - Constants: `ControlledGroup`, `RecruitKind`, `RoleKind`, `HighlightMilliseconds` (2000) and `RecruitWaitMilliseconds` (10 000).
  - Static members: `Roles`, `CopyIds`, `People`, `LastEvent`, `RecruitOf`, `Labels(copy, people)`, `Order`, `Activity` and `SiteLabel`.
  - Records: `Role`, `Person`, `Header`, `Group`, `Row`, `Detail`, `JobLine`, `Empty` and `View`.
  - State: `Selected` and `GoneLabel`.
  - Methods: `Select`, `Reset`, `Build(copy, readback, epoch, survivor, result, inFlight, now)`, and the static `Recruit(view)` and `Job(view, role)`.
  - Error codes: `CAMP_ROSTER_ROW`, `CAMP_ROSTER_SCOPE` and `CAMP_ROSTER_TARGET`.
- **`FoundationCampInteraction`:**
  - Records: `Terms(Kind, Request, Subject, Quantity, Price)`, `Submission(Sequence, Tab, Terms, Watermark)` and `Outcome(Submission, Status, At)` with `Accepted`.
  - Members: `InFlight`, `Track`, `Resolve`, `Result`, `Dismiss`, and `Accepts`, which now also requires that nothing is in flight. `Close` and `Reset` clear the tracker.
  - `Snapshot(selected, food, quantity, feedback)` takes optional parameters.
- **`Observation` / frames.ndjson `campWindow`:**
  - Members: `Open`, `Tab`, `Pending`, `AtMainBuilding`, `RequestedEpoch`, `InFlight` (the in-flight kind), `Selected` (survivor ID), `Food` (food ID), `Quantity` and `Feedback` (a copy ID such as `camp.food.sold`, `camp.food.stale`, `camp.success.recruit` or `camp.error.not-completed`).
  - No stash money, stock or carried money is recorded.
- **Window private members:**
  - `FoundationCampWindow.cs`: `Submit(Tab, Terms?)`, `Settle`, `Refresh`, `UpdateTab`, `_quote`, `_roster`, `_readback` and `_epoch`.
  - Food partial: `DrawFood`, `DrawFoodRows`, `TextAt`, `QuantityCaption`, `QuantityField`, `Stepper`, `UpdateFood`, `ApplyFoodList`, `ApplyQuote`, `ApplyStepper`, `SelectFood`, `DecreaseQuantity`, `IncreaseQuantity`, `MaxQuantity`, `TypeQuantity`, `ApplyQuantity` and `SellQuote`.
  - People partial: `DrawPeople`, `HeaderCaption`, `DrawGroups`, `DrawDetail`, `JobRowControls`, `UpdatePeople`, `ApplyHeader`, `ApplyRoster`, `SurvivorRowControls`, `RowLabel`, `ApplyDetail`, `ShowJobs`, `PlaceJob`, `SelectSurvivor`, `BuyRecruit` and `ChangeJob`.
- **Final `_presenters` tuples** (each on `src/godot-game/game/foundation/<file>|KingdomZombies.Foundation.FoundationCampWindow|...`):
  - `FoundationCampWindow.Food.cs`: `DrawFoodRows(Control)`, `TextAt(Control,string,Rect,bool)`, `QuantityCaption(Control)`, `QuantityField(Control)`, `ApplyFoodList(FoodControls,View)`, `ApplyQuote(FoodControls,View)`, `ApplyStepper(Button,Stepper,int)` and `TypeQuantity(string)`.
  - `FoundationCampWindow.People.cs`: `DrawPeople(Control)`, `HeaderCaption(Control,string)`, `DrawGroups(Control,ScrollContainer,VBoxContainer)`, `DrawDetail(Control)`, `JobRowControls(Control,string)`, `ApplyHeader(PeopleControls,Header)`, `ApplyRoster(PeopleControls,View)`, `SurvivorRowControls(PeopleControls,string)`, `RowLabel(Button,int,int,int)`, `ApplyDetail(DetailControls,View)`, `ShowJobs(DetailControls,bool)` and `PlaceJob(JobControls,JobLine,float)`.
  - `_production` and `FoundationLanPermissionTests` are unchanged.
- **Control paths** (under `CampWindow/CampPanels/CampContent/`):
  - Food sales: `FoodHeading`, `StashMoney`, `Food_IT-08`, `Food_IT-09` and `Food_IT-10` (each with `Icon`, `Name` and `Detail`), `FoodEmptyHeading`, `FoodEmptyBody`, `SellHeading`, `InStash`, `QuantityCaption`, `QuantityDecrease`, `QuantityField`, `QuantityIncrease`, `QuantityMax`, `UnitPrice`, `Proceeds`, `StashAfter`, `SellButton`, `ProceedsNote` and `SaleFeedback`.
  - People:
    - Header: `RecruitButton`, `FiresideCount`, `PopulationCount`, `CarriedMoney` and `RecruitReason`.
    - Roster: `Roster/RosterRows/Group_<key>`, `Roster/RosterRows/Survivor_<id>` (with `Highlight`).
    - Detail: `Detail/DetailBody/DetailName`, `DetailStatus`, `DetailActivity`, `JobReason`, `Job_<roleId>`, `JobRequirement_<roleId>`, `DetailEmptyHeading` and `DetailEmptyBody`.

## Verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` | Task 1 | 22fc143a | PASS 1/1 |
| | Task 2 | f542b14c | PASS 1/1 |
| | Task 3 | 7cb7c501, then dec485d0 after a comment-only fix | PASS 1/1 |
| | Task 4 | 2b3ac925 | PASS 1/1 |
| `--filter-class *Phase07CampTabTests` | Tasks 1, 3 and 4 | n/a | 9/9, then 21/21 and 21/21; 0 failed, 0 skipped |
| `--filter-class *Phase07CampInteractionTests` | Tasks 1, 2 and 4 | n/a | 12/12 each |
| `--filter-class *SuppressionTests` | Tasks 1 and 3 | n/a | 2/3; the one failure is the known R-67.positive (below) |
| `--filter-class *FoundationLanPermissionTests` | Task 2 | n/a | 6/6 |
| `verification/check.cjs --case engine.source-policy` | Task 2 | 9491073f | PASS 1/1 |
| | Task 4 | 48360265 | PASS 1/1 |
| `check.cjs --case basic.headless` | Task 2 | 9f778a85 | PASS 1/1 |
| | Task 4 | d13f5edc | PASS 1/1; frames carry the ten campWindow members |
| `check.cjs --group phase06.headless` | e71135b | be0c0b02-df9b-41b2-9049-d9f3e17cabb7 | **PASS 6/6** (world, start, inventory, combat, lifecycle, lan-privacy). In lan-privacy, guest-3 frames show `Tab: "People"` open with the camp scope and no unavailable close |
| Partial edge census (`edge-check.cjs 7`, own-edge gate) | Task 3 | n/a | exit 0. E153 and E154 are discovered; only later plans' edges are listed missing |
| `workspace-cleanup.cjs` (dry run) | e71135b | n/a | 117.8 GiB free on the checkout drive, 12.5 GiB on the profile drive |
| `check.cjs --pr` | e71135b34c330173a4aa561287b7a355adc73615 (clean) | 811dd181-ec6c-49d5-b5ad-adbb2b7096f9 | **PASS 4/4**, `failures` empty: basic.strict-build, basic.repository, basic.pure (596 passed, 0 failed) and basic.headless |

- **Known, and not a `--pr` failure:** R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) still fails with the stale `phase1-baseline-mtp` hash signature (expected `5ced3273…`). The test-project links changed again, so the actual hash differs. 07-30 rebinds it. The linked-source equality check passes.
- **C-16:** `git log --format=%h -1 -- src/godot-game/game/inspection/CampLayouts.cs src/godot-game/game/content/ui/camp-panels.json` prints `18e77bc` after Task 2, after Task 4 and at plan close.
- **Not run:** no game window opened. No rendered group, rule suite, full census or binding chain ran.

**Reproduction** (from the worktree root, with `PHASE1_ROOT` set to it for the DLL):
- `node src/godot-game/tools/game-tests/check.cjs --pr`
- `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless`
- `node src/godot-game/tools/verification/check.cjs --case engine.source-policy`
- `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampTabTests`
- the plan's Task 3 `node -e` own-edge gate over `edge-check.cjs 7`

**Cleanup:** `workspace-cleanup.cjs --apply --path` deleted the `imported-game` payloads of 9f778a85, d13f5edc, be0c0b02 and 811dd181. Every report, summary and frames file is kept until phase end. The strict-build and source-policy runs created no bulky payload.

## Contracts for later plans (verbatim from the plan)

- **07-24 (Main building tab, site panel).** Submit orders through `FoundationCampWindow.Submit` with `FoundationCampInteraction.Terms`. Use `Track`/`Resolve`/`Result`/`Dismiss` with camp.pending.order. Reuse `FoundationCampRoster.SiteLabel` for site titles and the order and activity texts. Fill only the Main arm. Do not add a second submit path or tracker.
- **07-25 (world cues and audio).** Add AU-26 at the tab and button handlers of both partials, and AU-25 where `Observe`/`Submit` receive a rejected `Outcome`, once per Submission sequence. Recruit, job and payment sounds stay keyed on committed CampEvents (07-09). This plan plays no sound.
- **07-26 (hardening).** Measure the roster rebuild cost with 100 survivors beside the continuous camp scope (C-10). Check the activity TargetId conventions above against the delivered duty plans.
- **07-27 (headless scenarios).** Drive People and Food sales through the control paths above, and observe `campWindow.Selected`, `Food`, `Quantity`, `Feedback` (copy IDs such as `camp.food.sold`, `camp.food.stale`, `camp.success.recruit`, `camp.error.not-completed`) and `InFlight`. Include a host and guest stale sale (D-14), a recruit, a job change, a live clamp and an all-stock-zero view.
- **07-28 (rendered).** At 1280x720, check the People header and grouped roster, with away, controlled, waiting and fireside-overflow states, a long-name ellipsis and the 2 s highlight. Check the food quote with typing, decrease and increase, Max, the clamp and a stale-sale race on host plus one guest (Phase 6 decision 49). Check the settled view with the HUD action row uncovered, and that digits typed into `QuantityField` stay in the field.

Implementation notes for those plans:
- The window's `UpdateTab()` dispatches Food and People. 07-24 adds its Main arm there and in `DrawContent`.
- `Settle` resets the quote only after an accepted camp-sell.

## Hand-offs (verbatim from the plan)

- **Activity TargetIds (07-14, 07-16, 07-22).** The People activity line reads Guarding targets as a wall site ID or null, Gathering targets as a plant ID, and Building and Repairing targets as a site ID. A different convention needs a matching change to `FoundationCampRoster.Activity`. Record it in the providing plan's SUMMARY for 07-26.
- **07-30 (bindings).** Every changed C# file needs `current-replay.cjs --write`. `FoundationRoot.cs` is untouched by this plan.
  - Changed here:
    - the five new files: `FoundationCampQuote.cs`, `FoundationCampRoster.cs`, `FoundationCampWindow.Food.cs`, `FoundationCampWindow.People.cs` and `Phase07CampTabTests.cs`;
    - `FoundationCampInteraction.cs`, `FoundationCampWindow.cs` and `FoundationDiagnostics.cs`;
    - `EngineAccessPolicy.cs`, `FoundationLinkedSources.cs` and the proof project.
  - R-67.positive needs the `phase1-baseline-mtp` rebind.
- **07-31 (phase end).** basic.headless and the six phase06.headless rows ran green here after the People tab gained content. No rendered or rule suite ran.
- **Additional facts:**
  - Gathering also accepts a TargetId that is itself IT-08, IT-09 or IT-10.
  - A Wall, Tower or Clearing site on the `Center` side fails closed with `CAMP_ROSTER_TARGET`, because the catalog has only left and right side rows.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Roster record `JobLine` and `Labels(copy, people)`**
- **Found during:** Task 3.
- **Issue:**
  - C# forbids a nested record and a method with the same name in one class. The plan names both the record `Job` and the method `Job(View, string)`.
  - The ` · {n}` suffix is the TXT-01 `camp.people.name-suffix` row, which needs the catalog.
- **Fix:**
  - The record is `JobLine`, and the method keeps the plan's name `Job(view, role)`.
  - `Labels` takes the copy as its first parameter.
  - The private group builder is `Groups`.
- **Commit:** 6e5025b.

**2. [Rule 2 - Correctness] Observation serializes whole**
- **Found during:** Task 1, needed by Task 4.
- **Issue:** System.Text.Json ignores internal properties, so `campWindow = camp` would have written `{}`.
- **Fix:** Each `Observation` member carries `[JsonInclude]`.
- **Proof:**
  - An exact JSON assertion in `CampRequest_InFlight_RefusesFurtherPresses`.
  - The basic.headless (d13f5edc) and phase06.headless (be0c0b02) frames show all ten members.
- **Commit:** 0bbedad.

**3. [Rule 2 - Correctness] Feedback composition**
- **Found during:** Tasks 1 and 3.
- **Issue:** The plan joins a result line and state lines. Read literally, a stale sale would repeat the current stock in the clamp line.
- **Fix:**
  - Food feedback shows the sale result, then one state line (empty selected, invalid, clamp or unavailable). The clamp line is omitted under a stale line.
  - The People header reason shows the recruit result, then the host's current status line, for example `Survivor 9 joined the camp.` then the fireside-full reason.
  - The detail reason shows the job result, then a survivor-level block, the waiting detail or the opening line.
- **Commits:** 0bbedad, 6e5025b.

**4. [Rule 3 - Blocking] UIC-09 catch for updates**
- **Found during:** Task 2.
- **Issue:** The 07-13 catch sits in `Project()`, not in `Observe`.
- **Fix:** A new `Refresh()` wraps the result resolution and the tab update in the same catch, which covers `CAMP_QUOTE_*` and `CAMP_ROSTER_*` from `InvalidDataException`.
- **Commit:** 0177056.

**5. [Scope] Presenter tuples only for direct Godot calls**
- **Found during:** Tasks 2 and 4.
- **Issue:** The plan's examples include `DrawFood(Control)`, `UpdateFood()`, `SelectFood(string)`, `ApplyQuantity(string)`, `UpdatePeople()` and `SelectSurvivor(string)`.
- **Fix:** Those methods call no Godot API directly, so they get no tuple, which follows the 07-13 rule. The 8 Food and 12 People tuples meet the acceptance minimums of 3 and 4.
- **Commits:** 0177056, e71135b.

**6. [Process] Task 3 TDD commit shape**
- **Found during:** Task 3.
- **Issue:** Task 3 is marked `tdd="true"`.
- **Fix:** The roster model and its 12 facts landed in one `feat` commit instead of separate RED and GREEN commits. No MVP/TDD gate was active for this phase.
- **Commit:** 6e5025b.

**7. [Note] E154 job identity**
- **Found during:** Task 3.
- **Issue:** `Build` labels survivors from `SurvivorName(ordinal)` (D-22), so a Unicode name cannot reach `Build`.
- **Fix:**
  - The E154 verbatim and suffix proof runs through `Labels` and `Order`.
  - The identity proof asserts that the job request carries the selected survivor's exact ID.
  - The recruit `Terms.Subject` is the payer's survivor ID.
- **Commit:** 6e5025b.

**Total deviations:** 7, none of them architectural. **Impact:** none on the planned behavior. Two names differ from the plan (`JobLine`, `Labels(copy, …)`).

## Known Stubs

None added. 07-13's stub for the Main building arm stays and belongs to 07-24.

## Threat surface

- **T-07-86 to T-07-90:** mitigated as planned.
  - Terms carry exactly the visible values. `Submit` passes `Accepts`, which refuses presses while a request is in flight.
  - The readers fail closed with `CAMP_QUOTE_*` and `CAMP_ROSTER_*`. An unknown status disables its control with camp.error.unavailable.
  - The observation records IDs, a quantity, a copy ID and a kind only.
  - Quantity text holds at most 9 ASCII digits.
- No new endpoint, file access or trust boundary was added.

## Self-Check: PASSED

- All five created files exist.
- Commits 0bbedad, 0177056, 6e5025b and e71135b are ancestors of HEAD.
- Every task's acceptance criteria were re-run, and all passed.
- `--pr` 811dd181 passed 4/4 and phase06.headless be0c0b02 passed 6/6.
