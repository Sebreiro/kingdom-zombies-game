---
phase: 07-camp-economy-and-development
plan: "13"
subsystem: ui
tags: [csharp, godot, camp-window, input-routing, layout, headless, tier-1]
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-03 FoundationCampCopy (TXT-01/TXT-02 rows); 07-05 RequestRunCamp and the private camp scope with AtMainBuilding; 07-09 FoundationRoot._campCopy, hint geometry and the campClock/campCues diagnostics"
provides:
  - "Engine-free FoundationCampInteraction: main-building signal, scope request lifetime, routing, tabs, closing rules, Escape steps, click gate, header layout, bag limit, copy IDs and observation (B-12)"
  - "FoundationCampWindow in the single WorkspaceInput slot, wrapping the delivered inventory workspace (B-13), single requester of the camp scope"
  - "FoundationCampLayout: the one shared layout helper implementation (Bounds, Surface, Put, Flow, Width, Compact, Caption, Heading, BoundedHeading, ScrollFlow, ButtonAt, LabelAt, TextLine, Retire)"
  - "Workspace camp mode (OpenCamp, CloseCamp, CampMode) with the four UA-2 Stash header changes and bag/menu limit (24, 160, 1232, 480)"
  - "HUD Open inventory capture reason, WorldHint(instructions, reach) and the frames.ndjson campWindow observation"
affects: [07-18, 07-24, 07-25, 07-26, 07-27, 07-28, 07-30, 07-31]
actuals:
  tokens: 28300
  tasks: 4
  commits: 4
plan_head_before: e7893e1f3c69f5b3d30eb92b2322a9d0899ae553
plan_head_after: b34ddca173ecb00fda751f4d932246d32c91dc0e
tech-stack:
  added: []
  patterns:
    - "Camp view state lives only in the engine-free FoundationCampInteraction and FoundationInventoryInteraction (linked into the proof project); the Godot presenter draws what the model decides"
    - "One shared FoundationCampLayout; the workspace's private helpers are one-line guarded delegations that keep their delivered presenter tuples"
    - "The camp window holds one camp scope request per living control epoch, retried at most once per 1000 ms while absent"
key-files:
  created:
    - src/godot-game/game/foundation/FoundationCampInteraction.cs
    - src/godot-game/game/foundation/FoundationCampLayout.cs
    - src/godot-game/game/foundation/FoundationCampWindow.cs
    - src/godot-game/tests/verification/Phase07CampInteractionTests.cs
  modified:
    - src/godot-game/game/foundation/FoundationInventoryInteraction.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.Layout.cs
    - src/godot-game/game/foundation/FoundationInventoryWorkspace.External.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/FoundationHud.Live.cs
    - src/godot-game/game/foundation/FoundationDiagnostics.cs
    - src/godot-game/game/foundation/FoundationCoordinator.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
    - src/godot-game/tools/game-tests/headless.cjs
    - src/godot-game/tests/scenarios/phase06-headless.cjs
    - src/godot-game/tests/scenarios/phase06-drivers.test.cjs
key-decisions:
  - "07-13: the camp window is the single camp scope requester for every living control epoch (window open or not), so E routing, the UA-6 hint and access loss read one AtMainBuilding signal on host and guest"
  - "07-13: FoundationCampInteraction.Observe only reports the Closing; the presenter closes (CloseCamp, layer, model) so the Stash workspace is always closed through the delivered Close"
  - "07-13: Close camp starts at width 0 and grows from its real minimum size, so its left edge is frameWidth - 8 - minimum width (UA-2, UIC-22)"
  - "07-13: presenter tuples are added only for methods that touch Godot directly (14 FoundationCampLayout, 8 FoundationCampWindow); the workspace gained no new Godot-touching method"
patterns-established:
  - "07-18 and 07-24 add FoundationCampWindow partial files and fill DrawContent arms, call _model.Accepts(tab) before any submit and place controls through _layout and _copy"
requirements-completed: []
coverage:
  - id: D1
    description: "Engine-free camp window model, tracer through a real solo coordinator's camp scope, Version ignoring camp rows, bag Limit, E156 and E168"
    requirement: "ECON-02"
    verification:
      - kind: unit
        ref: "Phase07CampInteractionTests (12/12), including CampTracer_MainBuildingInteract_OpensStashWithStashSelected, Phase07_E156_OpenWindowKeepsWorldRunning and Phase07_E168_EscapeClosesPanelBeforeMenu"
        status: pass
    human_judgment: false
  - id: D2
    description: "Camp window presenter in the WorkspaceInput slot, shared layout, camp-mode Stash tab, HUD reason, campWindow observation"
    requirement: "NPC-01"
    verification:
      - kind: integration
        ref: "basic.headless and phase06.headless.inventory per task; engine.source-policy 1/1"
        status: pass
    human_judgment: false
  - id: D3
    description: "Main-building hint and the Phase 6 headless drivers through the camp window (changed regressions)"
    verification:
      - kind: integration
        ref: "check.cjs --group phase06.headless (c9a5d26f) 6/6 and --pr (137a8e45) 4/4"
        status: pass
    human_judgment: false
duration: 33min
completed: 2026-12-01
status: complete
---

# Phase 7 Plan 13: Camp Window Frame, Stash Tab and Input Routing Summary

**E within the main building now opens a production camp window, every time on Stash with the shared stash preselected through the ordinary host-authorized select. It uses the delivered Phase 6 frame (24, 112, 1232, 528). Four measured, right-aligned toggle tabs and Close camp sit in the Stash header row, and the HUD action row stays visible. The engine-free `FoundationCampInteraction` owns all of the window's view state. `FoundationCampWindow` owns the single `WorkspaceInput` slot and is the one requester of the private camp scope.**

## Performance

- **Duration:** about 33 min (15:41Z to 16:15Z, 2026-12-01)
- **Tasks:** 4 of 4
- **Files:** 4 created, 14 modified (1723 insertions, 132 deletions)

## Accomplishments

- **Task 1, tracer (570123b):**
  - `FoundationCampInteraction` provides `Tab`, `Route`, `EscapeStep`, `Closing`, `Signal`, `Header`, `Observation`, `Read`, `StashLimit`, `ContentFrame`, `Layout`, `CarriedLimit`, `Fit`, `Step`, `Observe`, `Decide`, `Show`, `Select`, `Close`, `Reset`, `NeedsRequest`, `Requested`, `CaptureId`, `ReachId`, `Accepts` and `Snapshot`.
  - `FoundationInventoryInteraction.Version` now skips `camp` (`pair.Key is not ("status" or "camp")`). Bag windows clamp to the new `Limit`, which `Close` and `Reset` clear.
  - The proof project links the model. Phase07CampInteractionTests passes 12/12.
  - Tracer gate: `⚡ Tracer verified end-to-end — expanding`. The class passed again after the commit.
- **Task 2 (d90df0a):**
  - Added `FoundationCampLayout`, `FoundationCampWindow` and the workspace camp mode (`OpenCamp`, `CloseCamp`, `CampMode`, `SelectStash`).
  - The camp header replaces CloseInventory only on the camp Stash tab. The Carried storage heading is now a `BoundedHeading`.
  - `FoundationRoot` composes `_camp`:
    - `WorkspaceInput = _camp`
    - `_camp.Input(input: @event)`
    - camp Observe, Release and Dispose
    - HUD `browsing: WorkspaceInput?.CapturesWorld == true`
  - Added 22 presenter tuples.
- **Task 3 (3f2dddf):**
  - The workspace helpers now delegate to `_layout`, with their delivered signatures and guards. Popup clamps to `_model.Limit ?? Bounds()`.
  - On the camp Stash tab, the Nearby inventories heading is omitted and Choose a nearby inventory moves to y 46.
  - The HUD `Observe(..., capture)` sets the Open inventory tooltip and `AccessibilityDescription`.
  - The diagnostics `Observe(..., camp)` writes `campWindow`.
- **Task 4 (b34ddca):**
  - `WorldHint(instructions, reach)`: the reach text replaces the stash sentence on host and solo, and a guest gets it as an extra line.
  - basic.headless now expects `Main building in reach (E). Safe to rest.`.
  - The lan-privacy and checkLooseItems drivers now go through the camp window. Added `CampHeader_RightAligned_UsesFlowWidth`.

## Delivered names

- **Model:** the names in the plan's artifact table, unchanged. The layout constants are `int`: `HeaderTop` 4, `HeaderSlot` 40, `HeaderRow` 48, `Gap` 8, `CarriedLeft` 336 and `Clearance` 16. `RetryMilliseconds` 1000 and `NoticeMilliseconds` 2000 are `long`.
- **Presenter:**
  - Members: `CapturesWorld`, `Handle`, `Input`, `Observe(readback, epoch, connected, now)`, `Release`, `Dispose`, `CaptureReason`, `ReachHint` and `Observation`.
  - Private members: `Open`, `Close(string?)`, `CloseWhenStashClosed`, `SelectTab`, `StepEscape`, `Editing`, `Project`, `EnsureLayer`, `Draw`, `DrawHeader`, `DrawContent`, `CloseFromHeader`, `RemoveLayer`, `ShowNotice`, `UpdateNotice` and `RemoveNotice`.
- **Control paths:**
  - Camp Stash tab: `InventoryWorkspace/InventoryPanels/CampTab_<Stash|People|Food|Main>` and `.../CloseCamp`. Every other delivered `InventoryWorkspace/InventoryPanels/...` path is unchanged.
  - Other tabs: `CampWindow/CampPanels/CampTab_<Tab>`, `CampWindow/CampPanels/CloseCamp`, `CampWindow/CampPanels/CampContent` and the pending label `CampWindow/CampPanels/CampContent/CampPending`.
  - Notice: `CampNotice` (24, 76, 580, 36, z 52).
  - The own inventory opened with I keeps `InventoryWorkspace/InventoryPanels/CloseInventory`.
- **frames.ndjson `campWindow`:** `{Open, Tab, Pending, AtMainBuilding, RequestedEpoch}`, or null when no observation exists.
- **Final `_presenters` tuples:**
  - On `src/godot-game/game/foundation/FoundationCampLayout.cs|KingdomZombies.Foundation.FoundationCampLayout`:
    - `Bounds(Control)`
    - `Surface(Control,string,Rect,float,Theme?)`
    - `Put(Control,Rect)`
    - `Flow(float,float,float,Control[])`
    - `Width(Control)`
    - `Compact(Button)`
    - `Caption(Control,string,int)`
    - `Heading(Label)`
    - `BoundedHeading(Control,string,float,float,float)`
    - `ScrollFlow(Control,string,Rect)`
    - `ButtonAt(Control,string,string,Rect,Action)`
    - `LabelAt(Control,string,Rect,bool)`
    - `TextLine(Control,string)`
    - `Retire(Control?)`
  - On `src/godot-game/game/foundation/FoundationCampWindow.cs|KingdomZombies.Foundation.FoundationCampWindow`:
    - `Input(InputEvent)`
    - `StepEscape()`
    - `Editing()`
    - `EnsureLayer()`
    - `Draw()`
    - `DrawHeader(Control)`
    - `DrawContent(Control)`
    - `ShowNotice(string)`
  - `_production` and `FoundationLanPermissionTests._native` are unchanged.

## Verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` (per task) | each task | 1883c5f4, b7dece19, 937bd85d, a929493d | PASS 1/1 |
| `--filter-class *Phase07CampInteractionTests` | 570123b | — | 12/12, 0 failed, 0 skipped (before and after the commit) |
| `--filter-class *Phase06InventoryInteractionTests` | Tasks 1, 2, 3 | — | 14/14 each |
| `--filter-class *Phase07CampWireTests` | Task 1 | — | 22/22 |
| `--filter-class *SuppressionTests` | Task 1 | — | 2/3; the one failure is the known R-67.positive (below) |
| `--filter-class *FoundationLanPermissionTests` | Task 2 | — | 6/6 |
| `edge-check.cjs 7` own-edge gate | Task 1 | — | exit 0 (E156 and E168 present) |
| `verification/check.cjs --case engine.source-policy` | Tasks 2, 3 | 41c294ac, 1bf60746 | PASS 1/1 |
| `node --test phase06-drivers.test.cjs` | Tasks 2, 3, 4 | — | 147/147, 147/147, then 148/148 with the new test |
| `node --check phase06-headless.cjs` | Task 4 | — | ok |
| `check.cjs --case basic.headless` | Tasks 2, 3, 4 | ea1eb29b, 95805b75, 1df235ac | PASS 1/1 (Task 3 frames carry `campWindow`, including Open frames) |
| `check.cjs --case phase06.headless.inventory` | Tasks 2, 3 | 6bc277c1, 5a2c604e | PASS 1/1 |
| `check.cjs --group phase06.headless` | b34ddca | c9a5d26f-94f2-48a5-a14b-7c56e9db1683 | **PASS 6/6** |
| `workspace-cleanup.cjs` (dry run) | b34ddca | n/a | 119.1 GiB free on the checkout drive, 12.9 GiB on the profile drive |
| `check.cjs --pr` | b34ddca173ecb00fda751f4d932246d32c91dc0e (clean) | 137a8e45-1ae1-4b53-a569-1ac12c563143 | **PASS 4/4**: basic.strict-build, basic.repository, basic.pure (470 passed, 0 failed) and basic.headless |

- **Known, and not a `--pr` failure:** R-67.positive (`SuppressionTests.Scan_ActualRepository_AcceptsExactPermissions`) still fails at `EngineGeneratedTests.VerifyProducer` with the stale `phase1-baseline-mtp` hash signature. 07-30 rebinds it. The linked-source equality check passes.
- **Changed regressions:** basic.headless (RUN_WORLD_SAFE_HINT) and all six phase06.headless rows: world, start, inventory, combat, lifecycle and lan-privacy. lan-privacy and the leaveWorkspace helper changed.
- **Not run:** no game window opened. No rendered group, rule suite, edge census or binding chain ran.

**Reproduction** (from the worktree root, with `PHASE1_ROOT` set to it for the DLL):
- `node src/godot-game/tools/game-tests/check.cjs --pr`
- `node src/godot-game/tools/game-tests/check.cjs --group phase06.headless`
- `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampInteractionTests`
- `node --test src/godot-game/tests/scenarios/phase06-drivers.test.cjs`

**Cleanup:** `workspace-cleanup.cjs --apply --path` deleted the `imported-game` payload of this plan's seven headless runs: 137a8e45, 1df235ac, 5a2c604e, 6bc277c1, 95805b75, c9a5d26f and ea1eb29b. Every report, summary and frames file is kept until phase end. The two older `imported-game` folders (805d71e2 and fb93d81d) belong to earlier plans and were left in place.

## Contracts for later plans (verbatim from the plan)

- **07-18 (People and Food sales).**
  - Add `FoundationCampWindow.People.cs` and `.Food.cs` as partial files and fill the People and Food arms of `DrawContent(Control content)`.
  - Call `_model.Accepts(tab)` before any submit, and feed the quantity field's editing state into `FoundationCampInteraction.Step`.
  - Use `_layout` helpers and `_copy`.
  - A new engine-free file needs both the csproj link and a `FoundationLinkedSources.Paths` entry.
- **07-24 (Main building tab and site panel).**
  - Fill the Main arm, and reuse `FoundationCampLayout` (`BoundedHeading` for the site title) and the same camp scope request through the camp window. Do not add a second requester.
  - Extend `Decide` with the site priority (main building, then site, then Phase 6). Pass the site text through `WorldHint(reach:)` and `camp.hud.close-site-first` through the HUD `capture`.
- **07-25 (world cues).** Cues stay below z 50 and inside (24, 136, 1232, 504).
- **07-26 (hardening).** Measure the continuous camp scope's per-frame host-local cost with 100 survivors (C-10).
- **07-27 (headless scenarios).** Read `campWindow` in frames.ndjson and use the control paths above.

## Hand-offs (verbatim from the plan)

- **07-28 (rendered drivers, Pitfall 2).** `tests/scenarios/phase06-solo.cjs` (around the stash steps near lines 165 and 197) and `phase06-lan.cjs` (near line 198) must change:
  - E at the stash now opens the camp window on Stash with the stash preselected. Wait for `campWindow.AtMainBuilding` before pressing E.
  - `InventoryWorkspace/InventoryPanels/CloseInventory` becomes `.../CloseCamp` while the camp window is open.
  - The target list opens from `NearbyTarget`.
  - The Nearby inventories heading is absent, and the Choose a nearby inventory label sits at y 46.
  - Record each change as a changed regression.
  - Also observe the guest's hint `Main building in reach (E).` in the draws, and measure that the hint stays within its 97 px four-line budget at 1280x720 (UA-5, UA-6).
  - Check the settled view with the HUD action row visible and uncovered under every tab (UIC-10, UIC-12).
- **07-30 (bindings).** `FoundationRoot.cs` is hashed by pack-index. The changed C# files need `current-replay.cjs --write`, and the changed drivers need `ac08-bindings.cjs`. This plan runs no binding writer.
  - Rebind `FoundationRoot.cs` (pack-index) and every changed C# file: the three new Godot and model files, `FoundationInventoryInteraction.cs`, the three workspace files, `FoundationHud.Live.cs`, `FoundationDiagnostics.cs`, `FoundationCoordinator.cs`, `EngineAccessPolicy.cs`, `FoundationLinkedSources.cs`, the proof project and the new test class.
  - Rebind the changed drivers: `headless.cjs`, `phase06-headless.cjs` and `phase06-drivers.test.cjs`.
- **07-31 (phase end).** basic.headless and the six phase06.headless rows are changed regressions. The rendered Phase 6 rows follow 07-28.
- **07-28 additional note:** the camp Stash tab's `NearbyTarget` is disabled while a select is pending. A driver that activates it should first observe the settled stash external view, as the headless lan-privacy driver does.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] CampHeader test accepts the model alias**
- **Found during:** Task 4.
- **Issue:** `FoundationCampWindow.cs` calls the engine-free layout as `Model.Layout(` through `using Model = KingdomZombies.Foundation.FoundationCampInteraction;`. The plan's literal `FoundationCampInteraction.Layout(` therefore does not appear, and Task 4 may not edit the Task 2 file.
- **Fix:** `CampHeader_RightAligned_UsesFlowWidth` pins the alias line. It accepts `FoundationCampInteraction.Layout(` or `Model.Layout(`.
- **Files:** `src/godot-game/tests/scenarios/phase06-drivers.test.cjs`. Recorded in WINDOWS.md.
- **Commit:** b34ddca.

**2. [Rule 2 - Correctness] The model closes nothing itself**
- **Found during:** Task 1.
- **Issue:** The plan has `Observe` return the Closing.
- **Fix:** It only reports the Closing. `FoundationCampWindow.Close` closes the Stash workspace through `CloseCamp`, removes the layer and then closes the model, so no closing path skips the workspace's delivered `Close`. It is documented on the method.
- **Commit:** 570123b.

**3. [Rule 2 - Correctness] Close camp grows from its minimum size**
- **Found during:** Task 2.
- **Issue:** The delivered Close inventory starts with a 156 px placeholder width.
- **Fix:** Close camp starts at width 0, so `max(width, minimum)` is its real minimum width (UIC-22: controls grow from their real minimum size).
- **Commit:** d90df0a.

**4. [Scope] No new workspace presenter tuple**
- **Found during:** Task 2.
- **Fix:** `OpenCamp`, `CloseCamp` and `SelectStash` touch no Godot API directly. The camp branch of `Draw` sits inside the existing `Draw()` tuple, so no workspace tuple was needed.
- **Commit:** d90df0a.

**Total deviations:** 4, none of them architectural. **Impact:** none on the delivered behavior or the planned API.

## Known Stubs

- `src/godot-game/game/foundation/FoundationCampWindow.cs`, `DrawContent`:
  - On the People, Food sales and Main building tabs it draws only the `camp.pending.opening` line while the scope is pending. Otherwise the content frame is empty.
  - This is intentional. The People and Food arms belong to 07-18 and the Main building arm to 07-24 (outline note 4). This plan delivers their frame, header, loading line, focus order and capture.
  - Recorded in WINDOWS.md.

## Threat surface

- T-07-61 to T-07-65 are mitigated as planned:
  - T-07-61: the epoch-matched signal fails closed (`CampTracer_AwayOrUnrequested_DelegatesInteract`, `CampAccess_ClosingRules_FollowD05`).
  - T-07-62: diagnostics record booleans, a tab name and an epoch only. The 07-05 privacy class passes unchanged.
  - T-07-63: the capture layer, `WorldAllowed(panel: true)`, `Accepts` and the E168 order.
  - T-07-64: one request per epoch with a 1000 ms retry.
  - T-07-65: `Version` ignores camp rows, and a draw failure closes with `camp.error.unavailable`.
- No other endpoint, file access or trust boundary was added.

## Self-Check: PASSED

- All four created files exist, and the commits 570123b, d90df0a, 3f2dddf and b34ddca are on the branch.
- Every task's acceptance criteria were re-run, and all passed.
- `--pr` 137a8e45 passed 4/4, and phase06.headless c9a5d26f passed 6/6.
