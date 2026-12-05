---
phase: 07-camp-economy-and-development
plan: "25"
subsystem: foundation-presentation, foundation-audio, ui
tags: [csharp, godot, world-cues, world-art, camp-audio, e155, tier-1]
requires:
  - phase: 07-camp-economy-and-development
    provides: "07-03 camp.cue.* copy; 07-05 public Sites, Plants, Portals, Wildlife, People, Guards, CampEvents, Loot and Arrows rows; 07-08 AuthoredArtScale and 16 px/u; 07-09 cue table, ledger and player; 07-10 interruption events; 07-12 wildlife and carcass piles; 07-13/18/24 camp window, layout helper and request tracker; 07-16, 07-17, 07-20 to 07-23 plant, structure, repair, clearing, worker and guard rows"
provides:
  - "Engine-free FoundationCampCueState: work bars, waiting markers, 2 s interruption cues with the once-per-event (Id, Kind, At) ledger per session, geometry, stacking and the clamp box; the produced-art catalog (Art) for structures, plants, clearings, portals, wildlife, carcasses, guard posts and releases, and work poses; WorkAction"
  - "FoundationCampAudio triggers on 07-09's one table and ledger: TriggerKeys, RequestKeys, Material, Variant, completion and clearing plays, Progress (work plays) and Requests (AU-25, AU-26)"
  - "FoundationCampWorld (Godot): produced camp art under the actors; FoundationCampCues (Godot): the z 10 cue overlay"
  - "Camp window AU-25/AU-26 requests; FoundationActorArt work poses and WorkTool; frames.ndjson campWorldCues and campArt"
affects: [07-26, 07-27, 07-28, 07-29, 07-30, 07-31]
actuals:
  tokens: 59500
  tasks: 4
  commits: 4
plan_head_before: 06a464f89838d76c3909f6f26a5f5a09cc844d99
plan_head_after: d6aa053fb55582772d1636ef2d18cc0fc3d97183
tech-stack:
  added: []
  patterns:
    - "One engine-free linked model decides every cue, art part and work pose from public rows; the Godot presenters reconcile nodes by row ID and place what it returns"
    - "Presentation-only memory (falling clearings, moving animals, seen arrows, started cues) lives in the presenters' own model instances, never in host state"
key-files:
  created:
    - src/godot-game/game/foundation/FoundationCampCueState.cs
    - src/godot-game/game/foundation/FoundationCampWorld.cs
    - src/godot-game/game/foundation/FoundationCampCues.cs
    - src/godot-game/tests/verification/Phase07WorldCueTests.cs
  modified:
    - src/godot-game/game/foundation/FoundationCampAudio.cs
    - src/godot-game/game/foundation/FoundationCampAudio.Player.cs
    - src/godot-game/game/foundation/FoundationCampWindow.cs
    - src/godot-game/game/foundation/FoundationCampLayout.cs
    - src/godot-game/game/foundation/FoundationAppearance.cs
    - src/godot-game/game/foundation/FoundationAppearanceAssets.cs
    - src/godot-game/game/foundation/FoundationActorArt.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/game/foundation/FoundationDiagnostics.cs
    - src/godot-game/tests/verification/EngineAccessPolicy.cs
    - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
    - src/godot-game/tests/verification/FoundationLinkedSources.cs
key-decisions:
  - "07-25: an interruption cue starts on its first on-screen display while fresh; an event first seen 2000 ms or more after its At is handled silently, and the started-cue log (Shown) gains one entry per event per session"
  - "07-25: the sound ledger keeps 07-09's freshness rule (plays skipped only when Elapsed - At exceeds 2000 ms), so the E155 sound half is proven at 2001 ms; changing it would break Phase07CampAudioTests"
  - "07-25: a guard release starts for a new Arrows ID first seen within 2000 subunits of the post horizontally; the seen set is per slot and bounded by 4096"
  - "07-25: a malformed camp row or pack hides the camp art layer and records fault:{code} in campArt instead of throwing into the frame; the cue overlay hides on CAMP_CUE_ROW"
patterns-established:
  - "World cue evidence: campWorldCues.Visible lists {Kind}:{Subject}, campWorldCues.Shown lists {EventId}:{Kind}:{Subject}, campArt lists {id}:{partKey}"
requirements-completed: []
coverage:
  - id: D1
    description: "Tracer: a real solo coordinator buys left.tower.1; the produced frame part, the waiting marker, then the cream work bar within 20 u, gone beyond it"
    requirement: "NPC-07"
    verification:
      - kind: unit
        ref: "src/godot-game/tests/verification/Phase07WorldCueTests.cs#WorldCueTracer_BoughtTower_ShowsWaitingThenWorkBar"
        status: pass
    human_judgment: false
  - id: D2
    description: "Cue rules: labels, paid-repair health bar, interruption cues, inclusive 20 u range, clamp and stacking, fail-closed rows, E155 across republish and restore"
    requirement: "NPC-06"
    verification:
      - kind: unit
        ref: "Phase07WorldCueTests (WorldCue*, Phase07_E155_RepublishedEventsNeverReplayCues)"
        status: pass
    human_judgment: false
  - id: D3
    description: "Produced-art choice for structures, plants, clearings, wildlife, carcasses, guards and work poses over the packaged documents"
    requirement: "BUILD-05"
    verification:
      - kind: unit
        ref: "Phase07WorldCueTests (WorldArt_*)"
        status: pass
    human_judgment: false
  - id: D4
    description: "Sound triggers: completion material, clearing mark and fall, work progress, AU-25/AU-26 requests and variants"
    verification:
      - kind: unit
        ref: "Phase07WorldCueTests (CueAudio_*, CueSource_*); Phase07CampAudioTests 6/6 unchanged"
        status: pass
    human_judgment: false
  - id: D5
    description: "Native composition: camp art, cue overlay, triggered plays and frames.ndjson evidence"
    verification:
      - kind: integration
        ref: "basic.headless fffd6e88 (campArt 53 entries, no fault); phase06.headless bdb96c48 6/6; --pr c39d064c 4/4"
        status: pass
    human_judgment: false
  - id: D6
    description: "Rendered look at 1280x720 (bars, markers, cues inside the clamp box, produced tiers, frames, ruins, plants, clearings, portals, animals, carcasses, archers, work poses)"
    human_judgment: true
    rationale: "No game window may open before 07-31; 07-28 owns the rendered checks (Contracts for later plans)"
duration: 57min
completed: 2026-12-02
status: complete
---

# Phase 7 Plan 25: World Cues, Produced Camp Art and Triggered Camp Sounds Summary

**The working camp is now visible and audible in the native game. One engine-free `FoundationCampCueState` turns the public world into work bars, waiting markers and once-per-event Danger/Nightfall cues, and chooses the produced part for every structure, plant, clearing, portal, animal, carcass, archer and working survivor. `FoundationCampWorld` draws that art under the actors; `FoundationCampCues` draws the cues on a z 10 overlay inside (24, 136, 1232, 504). 07-09's single ledger and player now also play completion, clearing, work, AU-25 and AU-26 sounds. A real solo purchase of left.tower.1 shows its frame, the waiting marker and then the cream work bar; E155 holds across republish and a host capture/restore.**

## Performance

- **Duration:** about 57 min (2026-12-01T23:31Z to 2026-12-02T00:28Z)
- **Tasks:** 4 of 4
- **Files:** 4 created, 12 modified (4388 insertions, 29 deletions)

## Accomplishments

- **Task 1, tracer (1859f1c):** `FoundationCampCueState` with the Sites reader, the defenses.json art catalog, waiting marker and construction bar, anchor geometry, stacking and clamp; linked into the proof project and `FoundationLinkedSources.Paths`; `Phase07WorldCueTests` with 3 facts. Tracer gate: the automated verify passed before expansion (strict build e9560c1e, Phase07WorldCueTests 3/3, SuppressionTests 2/3 with only the known R-67.positive). ⚡ Tracer verified end-to-end — expanding.
- **Task 2 (621cda5):** every cue, art and trigger rule, E155, the window and layout sound hooks; 18 more facts (21/21).
- **Task 3 (14a3491):** `FoundationCampWorld`, camp documents and cached atlas parts in `FoundationAppearanceAssets`, the appearance projection and work actions, work poses and the `WorkTool` in `FoundationActorArt`, 18 presenter tuples.
- **Task 4 (d6aa053):** `FoundationCampCues`, trigger sample loading, `ObserveWork` and `Interface` in the player, the root wiring and the frames.ndjson fields, 13 presenter tuples.

## Delivered names

- **`FoundationCampCueState`** (engine-free, linked): constants `WorkRangeSubunits` 20 000, `CueMilliseconds` 2000, `HandledLimit` 4096, `ShownLimit` 64, `GapPixels` 8, `StackGapPixels` 4, `GroundScreenY` 540, `ActorTopPixels` 112, `ReachSubunits` 3000, `ReleaseSubunits` 2000, `WaitingGlyph` `o`, `Backplate`, `Track`, `Cream`, `HealthFill`, `Emphasis`, `RowCode` CAMP_CUE_ROW, `ArtCode` CAMP_CUE_ART; `Box`, `BarSize`, `MarkerSize`, `BarTrack`, `CopyIds`, `Shown`; `Build(copy, world, local, worldOffsetX, viewportWidth, sessionId, art)`, `Reset()`, `Sites(world)`, `WorkAction(world, survivorId, art)`; `CueKind`, `Cue`, `Site`.
  - Nested `Art`: `Parse(defenses, mainBuildings, world, map, corpses, common, guards, portals, assemblies, work, structures, towers)` (all but defenses optional), `Structure`, `TopPixels`, `Region`, `Atlas`, `MapNode`, `ClearingExtent`, `PlantReach`, `Plant`, `Clearing`, `Fall`, `Falling`, `Portal`, `Animal`, `Carcass`, `Post`, `Released`, `Guard`, `GuardSeconds`, `WorkPose`, `Pivot`, `Reset`, `WorkActions`, `ClearingStates`; records `Part`, `Sprite`, `Node`, `Tree`, `ClearingArt`, `PortalArt`, `GuardPost`, `GuardFrame`.
- **`FoundationCampAudio`**: `TriggerKeys`, `RequestKeys`, `Material(tier)`, `Variant(route, previous, draw)`; `Ledger.Take` adds the completion and clearing keys; `Progress(routes).Take(world, sessionId, local, variant)` and `Reset()`; `Requests.Add`, `Take`, `Count`, `Limit` 16. `EventCue` and `BoundKeys` are unchanged.
- **Player partial**: `Load` also loads every trigger variant sample; `Observe` re-picks multi-variant ledger samples; `ObserveWork(FoundationRunReadback?, string?, Node)`; `Interface(ImmutableArray<string>, Node)`; private `TriggerSamples`, `Chosen`, `Pick`.
- **`FoundationCampWindow.Sounds`** (`FoundationCampAudio.Requests`); private `Reject(Outcome?)` and `_sounded`. **`FoundationCampLayout(gateway, sounds = null)`**; private `Confirm` and `Hover`.
- **`FoundationCampWorld`**: `Project(JsonElement, long)`, `Drawn`, `Dispose()`; nodes `CampWorld` (z 0) with groups `Site_<id>`, `Scaffold_<id>`, `Plant_<id>`, `Clearing_<id>`, `Portal_<id>`, `Animal_<id>`, `Carcass_<id>`, `Guard_<slot>` (dots in IDs become `_`).
- **`FoundationCampCues`**: `Observe(readback, world, local, art, viewportWidth)`, `Visible`, `Shown`, `Hide()`, `Reset()`, `Dispose()`; layer `CampCues` (z 10, MouseFilter Ignore) with `Cue_<Kind>_<Subject>` ColorRects holding `Label`, `Glyph` or `Track`/`Fill`.
- **`FoundationAppearanceAssets`**: the ten camp documents in `_expected`; `CampArt()`, `Part(pack, key)`, `Common(spriteId)`. **`FoundationAppearance`**: `_camp`, `Art`, `CampArt`, private `Works`. **`FoundationActorArt.Apply(..., string? work = null)`**, private `Finish`, `CampArt`, `WorkSample`, `Tool`; node `WorkTool`.
- **`FoundationRoot`**: `_campCues` and private `ObserveCamp` (no Godot call; ShowWorld passes the viewport width).
- **`FoundationDiagnostics.Observe(..., worldCues, cueShown, campArt)`**.

### Final `_presenters` tuples (path and pipe on one line)

- `FoundationAppearanceAssets.cs|…FoundationAppearanceAssets|Part(string,string)`
- `FoundationActorArt.cs|…FoundationActorArt|Apply(Subject,long,Vector2,(double x, double y)?,string?)` (replaces the 4-parameter tuple) and `Tool(string?,double,int)`
- `FoundationCampWorld.cs|…FoundationCampWorld|`: `Dispose()`, `FoundationCampWorld(Node2D,MainThreadGateway,FoundationAppearanceAssets)`, `Project(JsonElement,long)`, `ProjectSite(Site,Art,Scene)`, `ProjectClearing(Site,Art,Scene)`, `DrawTree(Node2D,Art,Tree,bool,bool,double)`, `ProjectPlant(JsonElement,Art,Scene)`, `ProjectPortal(JsonElement,Art,Scene)`, `ProjectAnimal(JsonElement,Art,Scene)`, `ProjectCarcass(JsonElement,Art,Scene)`, `ProjectGuard(JsonElement,Art,Scene,ImmutableArray<Site>,ImmutableArray<(long Id, decimal X)>,Dictionary<string, decimal>)`, `DrawNodes(Node2D,Art,ImmutableArray<string>)`, `DrawCommon(Node2D,Sprite)`, `Group(string,string)`, `Place(string,Vector2)`, `Sprite(Node2D,AtlasTexture,Vector2,int)`, `Prune()`
- `FoundationCampAudio.Player.cs|…FoundationCampAudio|`: `ObserveWork(FoundationRunReadback?,string?,Node)`, `Interface(ImmutableArray<string>,Node)`
- `FoundationCampCues.cs|…FoundationCampCues|`: `Dispose()`, `Observe(FoundationRunReadback?,Node2D?,string?,Art?,double)`, `Hide()`, `Reset()`, `Layer()`, `Controls(Control,Cue)`, `Apply(Entry,Cue)`, `Text(Control,string)`, `Fill(Control,string,string)`, `Place(Control,int,int,int)`, `Remove(string)`
- `_production` is unchanged.

### frames.ndjson fields (sample entries from basic.headless fffd6e88)

- `campArt`: `["left.clearing.1:intact", "left.tower.1:site-tower", "left.wall.1:site-wall", "main:tier-1-intact", …]` (53 entries, no `fault:`), null before camp rows are projected.
- `campWorldCues`: `{"Visible":[],"Shown":[]}`; with cues, Visible holds `Work:left.tower.1` or `Waiting:left.tower.1` and Shown `7:InterruptedDanger:survivor-02`.
- `campCues` keeps 07-09's `{EventId}:{Kind}:{RouteId}` format and now lists `0:Interface:ui.action.cancel`, `0:Interface:ui.action.confirm` and `0:Work:…` plays. No money or stock is recorded.

## Keys each rule uses

- **Structures (defenses.json):** `site-wall`, `site-tower`; `{kind}-N-frame`, `{kind}-N-frame-damaged` below 0.25; tier states `{kind}-N` (intact, above 0.75), `-damage-light` (above 0.4), `-damage-heavy`; ruins `{kind}-N-ruin`; main frames `main-N-frame(-damaged)`. **main-buildings.json:** `tier-N-intact|damage-light|damage-heavy|defeated`, overlay `scaffold`. Anchors: DT-10 `collision.rect` bottom-centre (tower-1 (22, 48)); main and markers bottom-centre.
- **world.json / map.json:** plant nodes `{plant}.base`, `{plant}.stock.{n}`; clearing nodes `{clearing}.trunk.{n}`, `{clearing}.leaves.{n}`; `stump` and `tree-mark` parts; `clearingStates` intact, marked-paid, chopping, cleared-stump, falling-left, falling-right; portal nodes `{portal}.0|1`.
- **common.json (via corpses-wildlife.json):** living `common.r.9243` (rabbit), `common.r.9140` (deer); clips `bunny_walk`, `deer_run`; carcass endpoints `common.r.9577`, `common.r.10791`; the portal ruin is the final frame of `portal-assemblies.json` `clips.destroying` (`common.clip.2573`, endpoint `common.s0.16752`).
- **guards.json:** frames `torso-0..4` / `arms-0..4` with anchors, `timing.stop` 0.625 s; DT-11 sockets from towers.json; main posts at main X ∓ 11 000 with the attachment height `(88 - 40) × 2`.
- **work-special.json:** actions Build, Repair (hammer), Chop (axe.0-3 by sample), Gather, Carry; components with pivots.
- **Audio routes:** complete-wood `structure.begin-complete.wood-complete`, complete-metal `…metal-complete`, tree-mark `tree.clear.mark`, tree-chop `tree.clear.chop`, tree-fall `tree.clear.fall`, work-wood `work.build-repair.wood-build-repair`, work-metal `…metal-build-repair`, rejected `save.error.invalid-action`, ui-hover/confirm/cancel `ui.action.*`. work-wood, work-metal, tree-chop, tree-fall and ui-hover have two variants.
- **Packaged keys that differed from the plan:** none. The work-special atlas path is written `src/godot-game/assets/characters/work-special.png` in the pack; the catalog normalises it to `res://assets/characters/work-special.png`.

## Camp-window buttons and sound hooks

- Created through `ButtonAt` (press → ui-confirm, mouse entry → ui-hover): Close camp, Sell and quote buttons (Food), Recruit and `Job_<role>` (People), `MainOrder_<kind>` (Main), CloseSite, SiteSelector and `SiteChoice_<id>` (site panel).
- Built outside `ButtonAt`: the four header tabs (explicit ui-confirm in `SelectTab`), the site panel `Order_<kind>` buttons (ui-confirm when `Submit` sends terms), and the Food rows (`Food_<id>`) and People rows (`Survivor_<id>`), which stay silent because their partial files are outside this plan's file list (hand-off below).
- ui-cancel: Close camp (header), I and Escape closing the window (including the Stash workspace closing itself on user input), CloseSite from its button, I and Escape. Silent and access-lost closes add nothing. AU-25 `rejected` once per Submission sequence from `Track` (in `Settle`) and from `Resolve` (window and site panel).

## Verification

| Command | Revision | Invocation | Result |
|---|---|---|---|
| `check.cjs --case basic.strict-build` | Task 1 / 2 / 3 / 4 | e9560c1e / 3a1d3f30 / 4e791193 / ef073fb5 | PASS 1/1 each |
| `--filter-class *Phase07WorldCueTests` | Tasks 1, 2, 3, 4 | n/a | 3/3, 21/21, 21/21, 21/21; 0 failed, 0 skipped |
| `--filter-class *SuppressionTests` | Task 1 | n/a | 2/3; only the known R-67.positive (`VerifyProducer`, stale `phase1-baseline-mtp`) |
| `--filter-class *Phase07CampAudioTests` | Tasks 2, 4 | n/a | 6/6 each |
| `--filter-class *Phase07CampTabTests`, `*Phase07SitePanelTests`, `*Phase07CampInteractionTests` | Task 2 | n/a | 21/21, 21/21, 12/12 |
| `--filter-class *FoundationLanPermissionTests` | Tasks 3, 4 | n/a | 6/6 each |
| `verification/check.cjs --case engine.source-policy` | Task 3 / 4 | 1385c1a6 / 21d924fc | PASS 1/1 each |
| `check.cjs --case basic.headless` | Task 3 / 4 | 2c1487d2 / fffd6e88 | PASS 1/1 each; Task 4 frames carry campArt (53 entries, no fault) and campWorldCues |
| `check.cjs --group phase06.headless` | d6aa053 | bdb96c48-f31b-4370-9fac-f79eceeb1a2b | **PASS 6/6**; host, guest and solo frames draw camp art with no fault |
| `workspace-cleanup.cjs` (dry run) | d6aa053 | n/a | 116.2 GiB free on the checkout drive, 12.5 GiB on the profile drive |
| `check.cjs --pr` | d6aa053fb55582772d1636ef2d18cc0fc3d97183 (clean) | c39d064c-c47e-49fa-b942-ec7784d833d6 | **PASS 4/4**, `failures` empty: basic.strict-build, basic.repository, basic.pure (745 passed, 0 failed) and basic.headless |

- **Known, not a `--pr` failure:** R-67.positive still fails with the stale `phase1-baseline-mtp` signature; 07-30 rebinds it.
- **Not run:** no game window opened; no rendered group, rule suite, full edge census or binding chain ran.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Correctness] Ledger freshness stays 07-09's**
- **Found during:** Task 2 (E155).
- **Issue:** E155 says an event first seen 2000 ms or more after its At is handled without a sound, but 07-09's ledger plays at exactly 2000 ms (`Phase07CampAudioTests.CampAudioLedger_RestoredOrStaleEvents_NeverReplay` steps 2000 ms and expects a play).
- **Fix:** the cue uses the 2000-ms-or-more rule; the ledger keeps its rule; E155 proves the sound half at 2001 ms. Recorded in WINDOWS.md for 07-26.
- **Commit:** 621cda5.

**2. [Rule 2 - Robustness] Camp art faults do not throw into the frame**
- **Found during:** Task 3.
- **Fix:** `FoundationCampWorld.Project` catches CAMP_CUE_ROW/CAMP_CUE_ART, hides its layer and records `fault:{code}` in `campArt`; the overlay hides on CAMP_CUE_ROW; the work-action lookup clears on a malformed row.
- **Commits:** 14a3491, d6aa053.

**3. [Rule 3 - Blocking] Body-length and member-name limits**
- `FoundationActorArt.DrawLiving` would pass 60 lines, so the work branch lives in `Finish`; `ShowWorld` gains one call to the engine-free `ObserveCamp` instead of four lines. Art records that clash with method names are `GuardPost` and `ClearingRow`; the overlay's control factory is `Controls`.
- **Commits:** 621cda5, 14a3491, d6aa053.

**4. [Scope] Interpretations within the plan text**
- `Art.Falling(site)` remembers the last state per clearing instead of taking (previous, current); `Released(post, arrows)` takes the post; guard releases use the horizontal distance; the Progress variant callback receives (route ID, units); `Requests` caps at 16 but duplicates and supersession keep it at four keys at most.
- **Commits:** 621cda5, 14a3491.

### TDD note

Tasks 1 and 2 carry `tdd="true"` on an execute plan. As in 07-01 and 07-05 to 07-24, each task's tests were committed with its implementation, because the hooked strict build rejects test code that does not compile. Recorded in WINDOWS.md.

**Total deviations:** 4, none architectural. **Impact:** none on the planned behavior; the ledger rule is a recorded hand-off.

## Known Stubs

None.

## Threat surface

T-07-121 to T-07-125 are mitigated as planned: (Id, Kind, At) keys per session with bounded FIFOs, the 2 s freshness window and progress baselines (E155, CueAudio_WorkProgress); bounded ledgers, collapsing requests, cached textures and reconciliation by ID; fail-closed readers (WorldCueRows_MalformedWire, WorldArt_PackagedContent); the guarded 2 MiB reader with an allowlist and res://assets atlas paths; public IDs, part keys and route IDs only in diagnostics. No new endpoint or trust boundary.

## Interpretation of the predecessor contracts (verbatim from the plan)

1. **Clearing sounds.** 07-21 asked for AU-14 on clearing OrderAccepted and OrderCompleted. OrderAccepted keeps 07-09's order-begin (AU-14) and adds tree-mark. OrderCompleted plays tree-fall (AU-13), because the asset plan files tree felling under AU-13 and AU-14 is the build and upgrade family. Structure completions play the AU-14 wood or metal completion.
2. **Gathering sound.** 07-16 named gathering as AU-12/AU-13 world work. Neither category covers picking (AU-12 build and repair, AU-13 trees), and the work-special Gather event names AU-30, which is not in 07-09's table. Gathering therefore gets the Gather work animation and no sound; adding AU-30 would be a new table row, which this plan does not invent.
3. **Work sounds from committed state.** Work is not a one-shot event. The work cues play on observed increases of committed progress (whole worker-seconds, or whole 10-health repair steps), keyed by site, order kind and tier, so a republish, a restore to the same value or damage never plays them.
4. **Never-completed destroyed frames.** 07-17 says such a frame leaves no ruin, while 07-24's panel model fails closed on a Destroyed row with Tier 0. The world art draws the unbuilt marker for that row instead of failing, so the world never goes blank over a valid host state.
5. **Interruption cues for spectators.** UA-7 ties interruption cues to the camera view, not to a living survivor, so spectators see them; bars and markers need the local living survivor's 20 u range.
6. **Hover sounds.** AU-26 hover plays on mouse entry over the camp window's ButtonAt buttons, including disabled ones, limited by the 40 ms route cooldown. Keyboard focus moves are silent; Enter and Space presses play ui-confirm through `Pressed`.

## Hand-offs received (verbatim from the plan; all addressed)

| From | Hand-off | Disposition |
| --- | --- | --- |
| 07-03 | Cue rows `camp.cue.*`; missing strings go back to the catalog | Used through `_campCopy` (Tasks 2, 4); no English literal (gates) |
| 07-05 | Key audio and cues on `CampEvents.Id` | Ledger keys (Id, Kind, At) per SessionId (Task 2) |
| 07-06, 07-07 | AU-16 and AU-17 play through 07-09's player | Unchanged 07-09 bindings; no second player |
| 07-08 | Authored art at `AuthoredArtScale` 2 at 16 px/u | Task 3 |
| 07-09 | OrderCompleted wood or metal, AU-12/AU-13 work, AU-25, AU-26, multi-variant selection; Player writer order; one `_campCopy` | Tasks 2 and 4; interpretations 1 to 3 |
| 07-10 | D-17 cue on InterruptedDanger and InterruptedNightfall | Task 2 cue, Task 4 overlay |
| 07-12 | Wildlife rows, `carcass.` Loot piles, corpses-wildlife art | Tasks 2 and 3 |
| 07-13 | Cues below z 50 inside (24, 136, 1232, 504) | Task 4 (z 10, clamp) |
| 07-16 | Plant stock layers; gatherer working rule | Tasks 2 and 3; sound per interpretation 2 |
| 07-17 | Frame, Completed and Destroyed art; AU-14; B-11 presenter half | Tasks 2 and 3; interpretation 4 |
| 07-18 | AU-26 at tab and button handlers; AU-25 once per Submission | Task 2 window and layout hooks |
| 07-19 | Hunting stays Phase 6 bow presentation; carcass piles; hauling has no event | Carry pose for Hauling and Delivering; no sound added |
| 07-20 | Destroyed tier is the ruin tier; paid-repair bar; repair OrderCompleted | Tasks 2 and 3; completion sound by tier |
| 07-21 | Clearing art, bar and waiting marker; clearing sounds | Tasks 2 and 3; interpretation 1 |
| 07-22 | Bar when Workers is above 0, marker when 0 | Tasks 1 and 2 |
| 07-23 | Tower and main anchors, archers aiming at TargetId, release on new Arrows rows, no attachment health bar; C-06 presentation half | Tasks 2 and 3 |
| 07-24 | Bars from the same Sites rows; AU-26 at site handlers; AU-25 rejected | Tasks 2 and 4 |
| Orchestrator | 07-26 owns RunCampClock.cs, RunCampResources.cs, RunCampGuards.cs, RunCampPeople.cs and sixteen earlier test classes | None is modified here (Task 1 list); Phase07CampAudioTests is read and run, not edited |

## Contracts for later plans (verbatim from the plan)

- **07-26 (hardening).** The world cue model reads only public rows; include the Sites, Wildlife, Guards and CampEvents rows of a 100-survivor camp in the measured world. Re-run Phase07WorldCueTests after any Core fix.
- **07-27 (headless scenarios).** Read frames.ndjson `campWorldCues.Visible` (for example `Work:left.tower.1`, `Waiting:left.tower.1`), `campWorldCues.Shown` (one entry per interruption event), `campArt` (for example `left.tower.1:tower-1-frame`) and `campCues` (completion, `Work` and `Interface` plays). Step at most 1 s around purchases, worker arrival, completion and nightfall (Pitfall 4).
- **07-28 (rendered).** At 1280x720 on solo and host plus one guest (D-49): the work bar and waiting marker within 20 u and gone beyond; the paid-repair bar falling and rising; a Danger and a Nightfall cue lasting 2 s once; cues inside the clamp box, under the HUD and panels and clear of the action row; produced structure tiers, frames, ruins, plants, clearings, portals, animals, carcasses, archers and work poses. Agent image notes per scenario; no listening verdict (A-15).

## Hand-offs (verbatim from the plan)

- **07-30 (bindings).** `FoundationRoot.cs` changed (pack-index hash): run `current-replay.cjs --write`, then `asset-bindings.cjs --write` and `text-data.cjs --author-documentation`, then `ac08-bindings.cjs --write`.
- **07-31 (phase end).** basic.headless and the six phase06.headless rows ran here; no rendered group or rule suite ran.

### Additional hand-offs from execution

- **07-30:** rebind every changed C# file: `FoundationCampCueState.cs`, `FoundationCampWorld.cs`, `FoundationCampCues.cs`, `Phase07WorldCueTests.cs` (new); `FoundationCampAudio.cs`, `FoundationCampAudio.Player.cs`, `FoundationCampWindow.cs`, `FoundationCampLayout.cs`, `FoundationAppearance.cs`, `FoundationAppearanceAssets.cs`, `FoundationActorArt.cs`, `FoundationRoot.cs`, `FoundationDiagnostics.cs`, `EngineAccessPolicy.cs`, `FoundationLinkedSources.cs` and the proof project. R-67.positive needs the `phase1-baseline-mtp` rebind.
- **07-26 (or the orchestrator):** the Food rows (`Food_<id>`, `FoundationCampWindow.Food.cs`) and People rows (`Survivor_<id>`, `FoundationCampWindow.People.cs`) are built outside `ButtonAt` and play no AU-26 sound on press or hover; adding `Sounds.Add(key: "ui-confirm")` in `SelectFood` and `SelectSurvivor` closes it. The ledger freshness rule (Deviation 1) is the other open item.
- **07-27:** a production start with authored sites needs `Start(host: false, read: Phase06LoadTests.Resource)`; in this camp a bought left.tower.1 frame got a worker within 90 s of world time.

## Cleanup

Results were recorded first. Then `workspace-cleanup.cjs --apply --path` deleted only the `imported-game` payloads of 2c1487d2, fffd6e88, bdb96c48 and c39d064c. Every report, summary and frames file is kept until phase end. Strict-build and source-policy runs created no bulky payload.

## How to reproduce

From the worktree root at d6aa053, with `PHASE1_ROOT` set to that root for direct DLL runs:

```
node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07WorldCueTests
dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class *Phase07CampAudioTests
node src/godot-game/tools/verification/check.cjs --case engine.source-policy
node src/godot-game/tools/game-tests/check.cjs --case basic.headless
node src/godot-game/tools/game-tests/check.cjs --group phase06.headless
node src/godot-game/tools/game-tests/check.cjs --pr
```

## Self-Check: PASSED

- All four created files exist.
- Commits 1859f1c, 621cda5, 14a3491 and d6aa053 are ancestors of HEAD; `git rev-list --count 06a464f..HEAD` was 4 before this summary.
- Every task's acceptance criteria were re-run and passed; `--pr` c39d064c passed 4/4 and phase06.headless bdb96c48 passed 6/6.
