---
phase: quick-261221-lln
plan: 01
type: execute
wave: 1
depends_on: []
files_modified:
  # Task 1: main building and its chest, content to screen
  - src/godot-game/game/foundation/camp/cues/CampArtScale.cs
  - src/godot-game/game/foundation/camp/cues/CampArtLayer.cs
  - src/godot-game/game/foundation/camp/cues/CampArtLayout.cs
  - src/godot-game/game/foundation/camp/cues/CampWorldScene.cs
  - src/godot-game/game/foundation/camp/cues/CampArtModel.cs
  - src/godot-game/game/foundation/camp/cues/CampArtReader.cs
  - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
  - src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs
  - src/godot-game/tests/verification/WorldProportionTests.cs
  - src/godot-game/tests/verification/Phase07WorldCueTests.cs
  # Task 2: every other camp object
  - src/godot-game/game/foundation/camp/cues/CampArtSprite.cs
  - src/godot-game/game/foundation/camp/cues/CampGuardPost.cs
  - src/godot-game/game/foundation/camp/cues/CampWorldGroups.cs
  - src/godot-game/game/foundation/FoundationWorld.tscn
  # Task 3: animal arrow boxes, specification amendment 17.3 and its hash cascade
  - src/godot-game/core/camp/resources/CampWildlifeResources.cs
  - src/godot-game/tests/verification/Phase07WildlifeTests.cs
  - specs/0.1/initial-spec.md
  - src/godot-game/game/content/schema/fields-foundation.json
  - src/godot-game/game/content/schema/fields-items-combat.json
  - src/godot-game/game/content/packs/text-data.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/game/content/packs/compatibility.json
  - src/godot-game/game/content/pack-index.json
  - docs/content/fields.md
  # Final verification (the orchestrator's own fresh subagent, after Task 3 and its code review): record only
  - .planning/quick/261221-lln-world-proportions/261221-lln-SUMMARY.md
autonomous: true
requirements: [QUICK-261221-LLN]

estimate:
  # Tasks 1 to 3 only, each in its own fresh executor subagent (about 60k, 60k and 40k). The final verification
  # section runs in a separate fresh subagent and is not counted here.
  tokens: 160000
  raw_tokens: 160000
  tasks: 3
  confidence: low

must_haves:
  truths:
    - "Next to the unchanged 2 u survivor (1.75 m), the tier 2 and tier 3 main hall is drawn 8 u wide and 3.875 u tall, standing on the ground line, with its door opening 2.25 u (wood) and 2.375 u (metal) tall, about 2.0 m"
    - "The chest by the main building is drawn on its own at 0.35 of its old size, about 0.83 u wide and 0.74 u tall (knee to hip), with its centre 3.84 u from the main x, inside the unchanged 4 u stash reach; the crates and the campfire use the same prop scale"
    - "Main construction frames and main rubble are drawn at the hall scale; walls, towers, site markers, the scaffold overlay, trees, fruit trees and portals keep their drawn size, each within about 1.2 times real size or kept by an exemption recorded in the plan and the SUMMARY (wall 3, fruit tree, portal)"
    - "Camp archers are drawn about 2 u tall; each tier 3 main-building archer stands on a tower-1 platform at its unchanged ±11 u post, at the tower-1 socket height that Core releases its arrows from"
    - "Stumps (0.5), berry bushes (0.625, scaled about their base), rabbits and rabbit carcasses (0.25) and deer and deer carcasses (0.625) are drawn at real size with their feet or base on the ground line"
    - "An animal's arrow box follows its drawn size: a rabbit 0.4 u wide and 0.4 u tall, a deer 2 u wide and 1.6 u tall; hunters still aim at the box centre and hit"
    - "No site x, guard post x, interaction radius, collision rect, stash reach, camera value or inspection-hub file changes, and the drawn keys `{id}:{part}` that frames.ndjson records stay the same"
    - "Specification amendment 17.3 records the change and every recorded hash that depends on specs/0.1/initial-spec.md is refreshed"
    - "The pull-request checks, the camp headless group, the hash-cascade cases and the selected rendered cases pass once at the end, and the agent's review of their captures confirms the new proportions"
  artifacts:
    - path: "src/godot-game/game/foundation/camp/cues/CampArtScale.cs"
      provides: "Engine-free per-object scale table: factor of every drawn camp part and wildlife species, and world pixels per art pixel"
      contains: "Hall"
    - path: "src/godot-game/game/foundation/camp/cues/CampArtLayout.cs"
      provides: "Main-building composition from its parts, the drawn layers of any part, and scaled map-node layers"
      contains: "sourceComposition"
    - path: "src/godot-game/game/foundation/camp/cues/CampArtLayer.cs"
      provides: "One drawn layer: pack, key, top-left offset from the ground anchor, scale and size in world pixels"
      contains: "Scale"
    - path: "src/godot-game/game/foundation/camp/cues/CampWorldScene.cs"
      provides: "The world projection record moved out of FoundationCampWorld to stay under the 500-line limit"
      contains: "CampWorldScene"
    - path: "src/godot-game/tests/verification/WorldProportionTests.cs"
      provides: "Pure Tier 1 proofs of the factors, the composed main building, the stash-reach chest, archers on platforms, plants, wildlife and animal boxes"
      contains: "Tier"
    - path: "src/godot-game/core/camp/resources/CampWildlifeResources.cs"
      provides: "Per-species animal arrow box"
      contains: "BoxSize"
    - path: "specs/0.1/initial-spec.md"
      provides: "Amendment 17.3 Realistic world proportions"
      contains: "### 17.3 Realistic world proportions"
  key_links:
    - from: "src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs"
      to: "src/godot-game/game/foundation/camp/cues/CampArtLayout.cs"
      via: "ProjectSite draws every layer that CampArtLayout.Layers returns for the chosen part"
      pattern: "CampArtLayout.Layers"
    - from: "src/godot-game/game/foundation/camp/cues/CampArtReader.cs"
      to: "src/godot-game/game/foundation/camp/cues/CampArtLayout.cs"
      via: "ReadMain hands each main tier (states and sourceComposition) to CampArtLayout.AddMain"
      pattern: "CampArtLayout.AddMain"
    - from: "src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs"
      to: "src/godot-game/game/foundation/camp/cues/CampArtLayout.cs"
      via: "TopPixels measures the tallest drawn layer, so world cues sit above the composed hall"
      pattern: "CampArtLayout"
    - from: "src/godot-game/core/camp/resources/CampWildlifeResources.cs"
      to: "src/godot-game/core/combat/RunProjectiles.cs"
      via: "Box(world, animal) now sizes by species; RunProjectiles and HuntDuty keep calling Box"
      pattern: "BoxSize"
    - from: "src/godot-game/game/content/schema/fields-foundation.json"
      to: "specs/0.1/initial-spec.md"
      via: "sourceSha256 pins the specification bytes"
      pattern: "sourceSha256"
---

<objective>
Draw every world object at real-world proportions next to the unchanged character (CONTEXT decision "Reference
size": the 2 u character is an adult of about 1.75 m, so 1 u is about 0.875 m). The main building and its chest are
the reported problem: the hall door is 4.4 m tall and the chest is taller than the survivor. The camp pixel art was
sized for the earlier 30-pixel survivor, and quick task 261219-m5e made characters 2 u tall without rescaling it.

Purpose: the creator asked for realistic proportions with light stylizing (CONTEXT "Strictness": structures up to
about 1.2 times real; a door about 2.0-2.1 m, a storey about 2.7-3 m, a chest 0.5-0.6 m tall and 0.8-1.0 m wide).
Collision and spacing follow the drawn size while positions stay anchored (CONTEXT "Footprint"). Every drawn world
object is measured (CONTEXT "Scope"). An object within about 10 % of real size stays as it is (Claude's discretion).

Output: an engine-free scale table and layout in the game layer that compose the main building from its parts, the
presenter drawing through them, tower-1 platforms under the tier 3 main-building archers, per-species animal arrow
boxes in Core, specification amendment 17.3 with its hash cascade, new pure tests, and one final round of checks.
No atlas is regenerated and no content JSON changes except the hash cascade.
</objective>

<execution_context>
@.claude/gsd-core/workflows/execute-plan.md
@.claude/gsd-core/templates/summary.md
</execution_context>

<context>
@AGENTS.md
@.planning/STATE.md
@.planning/quick/261221-lln-world-proportions/261221-lln-CONTEXT.md
@.planning/quick/261221-lln-world-proportions/261221-lln-RESEARCH.md
@.planning/quick/261220-r7k-rig-followups/261220-r7k-SUMMARY.md
@docs/workflow/local-testing.md
@docs/workflow/shared-game-tests.md
@docs/code/README.md

## Working rules

- Work only in this task checkout, branch `feature/261221-lln-world-proportions`. Every path is relative to the
  checkout root, and every command runs from it.
- Shell guard: a compound command that contains the text "git" anywhere is refused. Run every git or gh command on
  its own. Call GSD tools as `node .claude/gsd-core/bin/gsd-tools.cjs ...`.
- Analyzers are the rule authority (docs/code/README.md). Use named arguments. In `src/godot-game/game/**` and
  `src/godot-game/core/**` (SCR0013): at most 500 newlines per file and per type, at most 20 methods (constructors
  count) and 15 fields per type, and at most 60 lines per member body (SCR0006). Today
  `FoundationCampWorld.cs` has exactly 500 lines and 20 methods; `CampArtCatalog` and `CampArtReader` each have
  exactly 20 methods. Add no method to these three types. New logic goes into existing method bodies or new types.
  `CampArtModel` (10 methods) has room.
- Do not touch the inspection hub (`src/godot-game/game/inspection/**`, including `BuildingPreview`, `WorldPreview`
  and `ScaleComparison.tscn`) or the files the asset-pipeline case `buildings.main-state` pins
  (`content/packs/main-assemblies.json`, `content/packs/camp-access.json`, `BuildingPresentationTests.cs`).
- Do not regenerate atlases or edit art JSON packs. Scale at presentation time only.
- Move no site x, guard post x, interaction radius, wall, tower or portal collision rect, or the 4 u stash reach
  (`config/map-sites.json`, `config/inventory.json`, `config/towers.json` stay byte-identical). Nothing needs to
  move: no shrunken object sits outside its own reach.
- The portal keeps its size and its `projectileRect` (orchestrator decision).
- Keep the drawn evidence keys: the main site still records `{site id}:{baked part key}` (for example
  `main:tier-3-intact`) and every guard still records `{slot}:{body}`. Add no new drawn key.
- Do not create an `AtlasTexture` or `ImageTexture` per frame; draw through `_assets.Part(...)` and
  `_assets.Common(...)`, which cache (docs/workflow/engine-defects.md, hub exit texture leak).
- Testing (creator rules): after each task run the strict build, the task's focused pure tests and the listed
  headless cases. The pull-request set, the camp headless group, the cascade cases, the docs group, the
  unchanged-files diff and the rendered cases run once, in the final verification section after Task 3. Make no game
  export build (no `phase06.packaged` and no full `--tier 2`, which includes it).
- Execution: the orchestrator runs each task in its own fresh executor subagent, in order (Task 1, Task 2, Task 3).
  Each task's action starts with "Starts from", which says what the earlier tasks left behind. After Task 3 the
  orchestrator reviews the whole branch itself and then runs the final verification section in another fresh
  subagent. Task executors do not review the branch, run the once-at-end checks or write the SUMMARY. Every task ends
  with its changes committed and a clean tree. In each commit message body, before the attribution line, add a
  `Checks:` line that names each verify command the task ran and its result, so the final verification can record
  them from `git log`.
- Headless and rendered cases need Godot: set `KZ_GODOT` to the pinned Godot 4.7.2 from the main checkout's
  `.local/tools/godot/` folder as docs/workflow/setup.md#godot describes.
- Commit after each task with a conventional message ending in the attribution line. Do not edit STATE.md; the
  quick workflow records the task row. Do not edit earlier quick-task or phase records.

## Measured before and after (1 u = 16 world px = 0.875 m; camp art is drawn today at 2 world px per art px)

Sizes are visible alpha bounds measured from the tracked atlases (research, plus planner measurements of the door
openings and a recomposition check). Factor multiplies today's 2 world px per art px; 1 means unchanged. Ratio is
the old drawn height divided by the 2 u character.

| Object | Defined at | Today (u / m) | Ratio | Real target | Factor | New (u / m) |
| --- | --- | --- | --- | --- | --- | --- |
| Survivor CH-01 (reference) | rig `ch01.tscn`, `RigActor.WorldScale` | 2.0 u / 1.75 m | 1.00 | 1.75 m | keep | 2.0 u / 1.75 m |
| Zombies, humanoid corpses | rig scenes | 1.89-2.16 u | 0.94-1.08 | 1.65-1.9 m | keep | unchanged |
| Held items, arrow | rig wardrobe, `arrow.svg` | 0.29-1.38 u; arrow 0.73 u | - | 0.3-1.5 m | keep | unchanged |
| Main hall facade, tier 2/3 (`wood`, `metal` 128x62 art px; door opening 22x36 wood, 22x38 metal) | `packs/main-buildings.json` parts, baked into `tier-2/3-*` | 16 x 7.75 u (14 x 6.8 m), door 4.5-4.75 u (3.9-4.2 m), floating 1.25 u above the ground line | door 2.25-2.4 | door 2.0-2.1 m, storey 2.6-3 m | 0.5 | 8 x 3.875 u (7.0 x 3.4 m), door 2.25-2.375 u (1.97-2.08 m), wall storey 3 u (2.6 m), on the ground line |
| Chest `chest-closed` (visible 19x17) | part; baked at `sourceComposition.chest` | 2.38 x 2.12 u (2.08 x 1.86 m); centre +7.7 u, outside the 4 u reach | 1.06 | 0.5-0.6 m tall, 0.8-1.0 m wide | 0.35 | 0.83 x 0.74 u (0.73 x 0.65 m); centre +3.84 u |
| Crates `boxes` and `boxes-damage-*` (visible 28x19) | part; `sourceComposition.boxes`, tier 1 facade | 3.5 x 2.38 u (3.1 x 2.1 m) | 1.19 | crate stack about 0.7 m | 0.35 | 1.23 x 0.83 u (1.07 x 0.73 m) |
| Campfire `fire` (visible 30x12) | part; `sourceComposition.fire` | 3.75 x 1.5 u (3.3 x 1.3 m) | 0.75 | ring about 1.1 m, flames 0.5 m | 0.35 | 1.31 x 0.53 u (1.15 x 0.46 m) |
| Tier 1 main (crates, fire, chest; no house) | `tier-1-*` compositions | as the props | - | props | 0.35 each | as the props |
| Main construction frames `main-1..3-frame(-damaged)` (160x88) | `packs/defenses.json` | 20 x 11 u (17.5 x 9.6 m) | 5.5 | scaffold around the hall | 0.5 | 10 x 5.5 u (8.75 x 4.8 m) |
| Main rubble `tier-2/3-defeated` (visible up to 122x21) | baked compositions | 15.3 x 2.6 u | - | as the hall | 0.5 | 7.6 x 1.3 u |
| Main rubble `tier-1-defeated` (visible 57x21) | baked composition | 7.1 x 2.6 u | - | as the props | 0.35 | 2.5 x 0.9 u |
| Scaffold overlay `scaffold` (visible 30x16, a braced bay) | `FoundationCampWorld.ProjectSite` | 3.75 x 2.0 u (3.3 x 1.75 m) | 1.0 | one scaffold bay, about 2.5-3 m by 2 m | keep (planner decision; research proposed 0.5 reading it as a trestle) | unchanged |
| Walls 1/2/3 and frames, ruins | `packs/defenses.json`; collision `map-sites.json` (`collisionRect [-2,-5,4,5]` for every tier, `artBoundsDoNotCollide: true`) | 3.9 / 4.9 / 6 u tall (3.4 / 4.3 / 5.25 m) | 1.9-3.0 | walls 1 and 2 (wood, reinforced wood): palisade 3-4 m, at most 4.8 m; wall 3 (metal-reinforced): fortified perimeter wall about 4.5-5 m, at most 6 m | keep (walls 1 and 2 within the cap; wall 3 by the recorded exemption below) | unchanged |
| Towers 1/2/3 and frames | `packs/defenses.json` | 5.5 / 8 / 10 u (4.8 / 7 / 8.75 m) | 2.75-5 | watch platform 5-8 m, at most 9.6 m | keep | unchanged |
| Site markers | `packs/defenses.json` | ground markers | - | - | keep | unchanged |
| Camp archers (`guards.json` torso and arms, visible 15x21) | `FoundationCampWorld.ProjectGuard` | 2.62 u (2.3 m) | 1.31 | 1.75 m | 0.75 | 1.97 u (1.72 m) |
| Tier 3 main archer posts | `CampArtCatalog.Post`; Core `GuardGeometry.MainMounts` | archer drawn 6 u up with nothing under it | - | stands on a platform | tower-1 platform drawn at the post (size unchanged, 5.5 u); post height = tower-1 socket height | archer 5.25 u up on the platform, matching Core's release basis |
| Oak, birch trees | `world/map.json` nodes, `packs/world.json` | 18.5 u (16.2 m) / 16.75 u (14.7 m) | 8-9 | 15-25 m | keep | unchanged |
| Stump `stump` (visible 25x16) | `FoundationCampWorld.DrawTree` | 3.1 x 2.0 u (2.7 x 1.75 m) | 1.0 | cut stump 0.5-0.8 m, as wide as the trunk | 0.5 | 1.56 x 1.0 u (1.37 x 0.88 m) |
| Tree mark `tree-mark` | `DrawTree` | cue icon | - | - | keep | unchanged |
| Berry bush base and stock (visible 30x19) | `world/map.json` nodes | 3.75 x 2.38 u (3.3 x 2.1 m) | 1.19 | 1-1.5 m | 0.625 | 2.34 x 1.48 u (2.05 x 1.3 m) |
| Fruit tree base and stock (73x80) | `world/map.json` nodes | 9.1 x 10 u (8 x 8.75 m) | 5.0 | 5-7 m, at most 8.4 m | keep (about 4 % over; recorded reason below) | unchanged |
| Portal back and front (45x67) | `world/map.json` nodes | 5.6 x 8.4 u (4.9 x 7.3 m) | 4.2 | fantasy object | keep (orchestrator decision) | unchanged |
| Rabbit living and walk (visible 10x14 in a 16x16 cell) | `CampArtReader` Living, `packs/common.json` | 1.25 x 1.75 u (1.1 x 1.5 m) | 0.88 | 0.35-0.4 m sitting | 0.25 | 0.31 x 0.44 u (0.27 x 0.38 m) |
| Deer living eat pose (36x20) and run frames (about 29x31) | `CampArtReader` Living, `packs/common.json` | eat 4.5 x 2.5 u (3.9 x 2.2 m); run about 3.9 u tall (3.4 m) | 1.25-1.94 | about 2 m long, 2 m to the head | 0.625 | eat 2.8 x 1.56 u (2.46 x 1.37 m); run about 2.4 u (2.1 m) |
| Rabbit carcass `common.r.9577` (visible 16x5) | `corpses-wildlife.json` endpoints | 2.0 x 0.62 u | - | 0.4 m long | 0.25 | 0.5 x 0.16 u |
| Deer carcass `common.r.10791` (visible 27x10) | `corpses-wildlife.json` endpoints | 3.4 x 1.25 u | - | 1.8 m long | 0.625 | 2.1 x 0.78 u |
| Animal arrow box (Core) | `CampWildlifeResources.Box` | both species ±0.25 u x 1.0 u | - | the drawn body | per species | rabbit ±0.2 x 0.4 u; deer ±1.0 x 1.6 u |
| Placeholder `Building` polygon (non-camp worlds only) | `game/foundation/FoundationWorld.tscn` | 6 u wide, peak 4 u, door 1 x 1.5 u (1.31 m, shorter than the survivor) | door 0.75 | as the hall | reshape | 8 u wide, eaves 3 u, peak 3.875 u, door 1.25 x 2.25 u (1.97 m) |
| Dropped items other than carcasses | not drawn in the world | - | - | - | n/a | - |
| Terrain and dressing (hill, cliff, rocks, grass, clouds) | drawn only by the hub world preview | - | - | - | out of scope | - |

Every factor stays at or above 0.2, so each art pixel covers at least 1.25 screen pixels at zoom 2.5 with nearest
filtering (0.25 x 2 x 2.5).

### Kept objects and their recorded reasons

Every object kept at factor 1 is within about 1.2 times its real size (CONTEXT "Strictness"), or has its exemption
recorded here. The SUMMARY repeats this list.

- **Wall 3 (6 u, 5.25 m): exemption recorded, kept (planner decision; the orchestrator offered a recorded reason or
  scaling the drawing only).** The first measurement used the palisade cap (4.8 m), which wall 3 exceeds by about
  9 %. Wall 3 is not a palisade: the specification's wall table names it "Metal-reinforced" and the asset plan
  (BL-06) builds it from the reinforced wall plus metal parts, so its real counterpart is a fortified perimeter wall of
  about 4.5-5 m, and 5.25 m is within 1.2 times that. Keeping it also keeps the three tiers rising visibly (3.4, 4.3,
  5.25 m); at the palisade cap (at most 5.49 u) it would stand only 0.5 m above wall 2. Its collision does not depend
  on the drawing (every wall tier shares `collisionRect [-2,-5,4,5]` with `artBoundsDoNotCollide: true`), so the
  kept drawing has no gameplay effect either way. Scaling it would mean a separate factor for `wall-3` and its frames,
  damage states, ruins and upgrade overlay while every other wall and tower part stays at factor 1.
- **Fruit tree (10 u, 8.75 m): kept.** A standard (full-size, not dwarf) fruit tree grows about 6-9 m, so 8.75 m is
  real size; it is about 4 % over the 8.4 m cap of the 5-7 m garden-tree target, inside the about 10 % rule (CONTEXT
  "Claude's Discretion").
- **Portal: kept.** A fantasy object with no real size; the orchestrator decided it keeps its size and its
  `projectileRect`.
- **Scaffold overlay: kept.** One braced scaffold bay of about 3.3 x 1.75 m is real size (planner decision; the
  research proposed 0.5, reading it as a trestle).
- **Walls 1 and 2, towers 1 to 3, oak and birch trees, site markers, the tree mark, survivors, zombies, humanoid
  corpses, held items and arrows: kept.** Each is within its real range in the table above, or is a ground marker or cue icon.

## Main-building composition (verified by the planner)

`packs/main-buildings.json` `tiers[].sourceComposition` gives, per tier, `facade` (a part key: `boxes` for tier 1,
`wood` for tier 2, `metal` for tier 3), `position` (the facade's top-left in the 160x88 canvas), `fire`, `chest` and
`boxes` (null for tier 1). `ReadMain` does not parse it today. Recomposing from the parts at factor 1 with the
pinned Python reproduced every baked `tier-N-intact` exactly (0 differing pixels) with the layers drawn in the order
facade, crates, fire, `chest-closed`, and with the state suffix applied to the facade and the crates (no suffix for
intact, `-damage-light`, `-damage-heavy`; the fire and the chest never change). The damaged states differ only by at most 35
debris pixels near the crates, which the composition leaves out. The defeated states contain extra fragments, so they
keep their baked image. In the baked canvas the facade's bottom sits 10 art px above the canvas bottom, which today
draws the hall floating 1.25 u above the walking line; the composition stands every layer on the ground line.
</context>

<tasks>

<task type="auto" tdd="true">
  <name>Task 1: Main building and its chest at real size, content to screen (thin end-to-end slice)</name>
  <files>src/godot-game/game/foundation/camp/cues/CampArtScale.cs, src/godot-game/game/foundation/camp/cues/CampArtLayer.cs, src/godot-game/game/foundation/camp/cues/CampArtLayout.cs, src/godot-game/game/foundation/camp/cues/CampWorldScene.cs, src/godot-game/game/foundation/camp/cues/CampArtModel.cs, src/godot-game/game/foundation/camp/cues/CampArtReader.cs, src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs, src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs, src/godot-game/tests/verification/WorldProportionTests.cs, src/godot-game/tests/verification/Phase07WorldCueTests.cs</files>
  <read_first>src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs (whole file, 500 lines), src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs (lines 45-105, 285-373), src/godot-game/game/foundation/camp/cues/CampArtModel.cs (lines 1-45, 109-147), src/godot-game/game/foundation/camp/cues/CampArtReader.cs (lines 15-75, 116-146, 180-202), src/godot-game/game/foundation/camp/cues/CampArtJson.cs, src/godot-game/game/foundation/hud/FoundationSpectator.cs (lines 14-22), src/godot-game/tests/verification/Phase07WorldCueTests.cs (lines 24-40, 176-210, 755-770, 1038-1046), src/godot-game/game/content/packs/main-buildings.json (the `tiers` array)</read_first>
  <behavior>
    - Tier 2 intact main (Completed, full health): the chosen part is still `main-buildings/tier-2-intact`, and its layers are `wood`, `boxes`, `fire`, `chest-closed` in that order; tier 3 uses `metal`; tier 2 at 30 % health uses `wood-damage-heavy`, `boxes-damage-heavy`, `fire`, `chest-closed`; tier 1 intact uses `boxes`, `fire`, `chest-closed`.
    - Facade layer: scale 1.0 world px per art px, top-left (-64, -62), size 128 x 62 (8 u x 3.875 u), bottom on the ground (Y + Height = 0).
    - Prop layers: scale 0.7; tier 2 `boxes` top-left (-73.8, -14); `fire` (-11.9, -11.2); `chest-closed` (53.45, -13.3) with size 16.1 x 13.3; tier 1 `boxes` top-left (-71.8, -14); every prop bottom is on the ground.
    - The chest's centre x, 61.5 world px = 3.84 u, is at most the main reach (`art.StructureReach(id: "main", main: true)` = 4000 subunits).
    - Door: the measured door openings (wood 36, metal 38 art px) times the facade scale divided by 16 give 2.25 u and 2.375 u: at least the 2 u survivor and at most 2.4 m (2.743 u).
    - TopPixels: tier 2 and tier 3 completed main 62; tier 1 completed 14; a main Frame (`main-2-frame`) 88; destroyed tier 3 (`tier-3-defeated`, single layer at scale 1.0, top-left (-80, -88)) 88; destroyed tier 1 (scale 0.7) 62; wall and tower parts keep one layer at scale 2 with top-left (-AnchorX x 2, -AnchorY x 2) and TopPixels = atlas height x 2 (the existing frame test stays green).
    - World cue: the tier 3 main repair cue of `WorldCueBox_Anchors_ClampAndStack` now has Frame.Y 337 (540 - round(62 x 2.5) - 8 - 40), inside the clamp box.
  </behavior>
  <action>
Starts from: branch `feature/261221-lln-world-proportions` at the planning commit (CONTEXT, RESEARCH and this PLAN
committed, clean tree, no code change yet, no pull request yet). This is the first task; it reads only the files in
its read_first list and this plan's context.

Per CONTEXT decisions "Reference size", "Strictness" and "Footprint", and the orchestrator's choice to scale at
presentation through a game-layer table and to compose the main building from its parts:

1. New `CampArtScale.cs` (internal static class, engine-free, namespace `KingdomZombies.Foundation.Camp.Cues`):
   the complete factor table from the measured table, as named constants with a one-line real-world rationale each:
   `Hall` 0.5, `Prop` 0.35, `Archer` 0.75, `Stump` 0.5, `Bush` 0.625, `Rabbit` 0.25, `Deer` 0.625. Methods:
   `Of(string pack, string key)` returns the factor of a drawn part: main-buildings keys starting `wood` or `metal`
   and `tier-2-`/`tier-3-` give Hall, keys starting `tier-1-`, `boxes`, `fire` or `chest` give Prop; defenses keys
   starting `main-` give Hall; world keys `stump` and `stump-birch` give Stump and keys starting `berry-` give Bush;
   every guards key gives Archer; everything else (walls, towers, markers, `scaffold`, trees, fruit, portal, common)
   gives 1. `Species(string species)` gives Rabbit for `rabbit`, Deer for `deer`, 1 otherwise.
   `Pixels(double factor)` returns `FoundationSpectator.AuthoredArtScale * factor` (world px per art px). The whole
   table lands now; Task 2 wires the consumers outside the main building.
2. New `CampArtLayer.cs`: sealed record with internal constructor (pack, key, x, y, scale, width, height), where x
   and y are the layer's top-left offset in world px from the object's ground anchor and width and height are the
   drawn size in world px; plus init properties `Rotation` (double, default 0) and `Z` (int, default 0) for Task 2.
3. New `CampArtLayout.cs` (internal static, engine-free):
   - `AddMain(CampArtModel model, JsonElement tier)`: reads the tier's `states` and `sourceComposition` with the
     `CampArtJson` readers (missing or malformed fields fail with CAMP_CUE_ART; `boxes` may be JSON null). For each
     of the states `intact`, `damage-light`, `damage-heavy` it builds the layer list facade, crates (when `boxes`
     is not null), `fire`, `chest-closed`, with no suffix for intact and `-damage-light` or `-damage-heavy` on the
     facade and crates keys, and stores it in `model.Compositions` under that state's baked key (for example
     `tier-2-damage-heavy`). Each layer: rect from `model.Rects[(MainBuildings, key)]` (missing key fails with
     CAMP_CUE_ART), `px = CampArtScale.Pixels(CampArtScale.Of(...))`, bottom-centre x
     `(position.X + rect.Width / 2.0 - canvasCentre) * CampArtScale.Pixels(CampArtScale.Hall)` where `canvasCentre`
     is half the width of the tier's baked intact rect (80), width and height `rect x px`, x = centre - width / 2,
     y = -height (every layer stands on the ground line; the authored 10 art px facade set-back is dropped on
     purpose, see context).
   - `Layers(CampArtModel model, CampArtPart part)`: the stored composition when `part.Pack` is main-buildings and
     `model.Compositions` holds `part.Key`; otherwise one layer at `Of(part.Pack, part.Key)`, top-left
     `(-part.AnchorX x px, -part.AnchorY x px)`, size `rect x px` (identical to today's drawing for factor 1).
4. `CampArtModel.cs`: add `Compositions` (`Dictionary<string, ImmutableArray<CampArtLayer>>`, ordinal comparer).
5. `CampArtReader.cs`: inside the existing `ReadMain` loop, after `AddTier`, call
   `CampArtLayout.AddMain(model: _model, tier: tier)`. No new method (20-method limit).
6. `CampArtCatalog.cs`: change only the body of `TopPixels`: a structure returns the rounded (away from zero)
   largest layer `Height` over `CampArtLayout.Layers(Model, part)`; a clearing keeps today's rule (Task 2 scales the
   stump). Update its summary. No new method.
7. `FoundationCampWorld.cs`: move the nested `Scene` record to the new file `CampWorldScene.cs` as
   `internal sealed record CampWorldScene` (same members; FoundationCampCueState already has its own `Scene`) and
   add `using Scene = KingdomZombies.Foundation.Camp.Cues.CampWorldScene;` so the call sites stay. Give `Sprite` a
   `float scale` parameter (world px per art px; `Scale = new Vector2(x: facing * scale, y: scale)`). In this task
   every existing call passes `FoundationSpectator.AuthoredArtScale` (factor 1, today's size); Task 2 switches the
   tree, plant, wildlife and guard calls to their factors. In `ProjectSite`, draw every layer of `CampArtLayout.Layers(model: art.Model, part: part)` at its
   (x, y) and scale instead of the single part sprite; keep the group key `part.Pack + "/" + part.Key`, the
   `_drawn` entry and the scaffold overlay unchanged (scaffold factor 1). Update the class and member summaries that
   say "at AuthoredArtScale". The file must stay at most 500 lines and 20 methods.
8. New `src/godot-game/tests/verification/WorldProportionTests.cs`: `public sealed class WorldProportionTests` in
   namespace `KingdomZombies.Phase1.Tests` with `[Trait("Tier", "1")]` only (no Group or Case trait, so `basic.pure`
   runs it), using `Phase07WorldCueTests.Packaged()` and directly constructed `CampCueSite` rows. Prove every
   behavior bullet with xUnit facts and Shouldly (double tolerance 1e-6). Document the measured door openings
   (36 and 38 art px) as named constants in the test.
9. `Phase07WorldCueTests.cs`: in `WorldCueBox_Anchors_ClampAndStack` change the main repair cue expectation from
   136 to 337 and rewrite its summary sentence (the tier 3 main building is now 62 world px tall, so its cue sits
   8 px above it; the risen actor cue still proves the clamp to the box top). Change nothing else in that file.
10. Commit. Then, if this branch has no pull request yet (check with `gh pr view` alone), push the branch and open
    a draft pull request targeting `dev` (docs/workflow/ai-collaboration.md), describing the scope and the pending
    checks. Do not mark it ready.
  </action>
  <verify>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build</automated>
    <automated>dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class KingdomZombies.Phase1.Tests.WorldProportionTests --filter-class KingdomZombies.Phase1.Tests.Phase07WorldCueTests --filter-class KingdomZombies.Phase1.Tests.Phase07ReviewTests --no-ansi --progress off</automated>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case phase07.headless.main-tiers</automated>
  </verify>
  <done>The strict build passes with no analyzer error (FoundationCampWorld.cs at most 500 lines and 20 methods);
the WorldProportionTests main-building facts, Phase07WorldCueTests (cue at 337) and Phase07ReviewTests pass;
`phase07.headless.main-tiers` passes with the same drawn keys; the change is committed and a draft pull request to
`dev` exists. (If the test host rejects `--filter-class`, run `node src/godot-game/tools/game-tests/check.cjs --case
basic.pure` instead and record that.)</done>
</task>

<task type="auto" tdd="true">
  <name>Task 2: Every other camp object at real size: archers on platforms, stumps, berry bushes, wildlife and carcasses, placeholder building</name>
  <files>src/godot-game/game/foundation/camp/cues/CampArtSprite.cs, src/godot-game/game/foundation/camp/cues/CampGuardPost.cs, src/godot-game/game/foundation/camp/cues/CampArtLayout.cs, src/godot-game/game/foundation/camp/cues/CampArtModel.cs, src/godot-game/game/foundation/camp/cues/CampArtReader.cs, src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs, src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs, src/godot-game/game/foundation/camp/cues/CampWorldGroups.cs, src/godot-game/game/foundation/FoundationWorld.tscn, src/godot-game/tests/verification/WorldProportionTests.cs</files>
  <read_first>The Task 1 files as Task 1 left them: src/godot-game/game/foundation/camp/cues/CampArtScale.cs, CampArtLayer.cs, CampArtLayout.cs, src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs (whole file), src/godot-game/tests/verification/WorldProportionTests.cs; then src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs (lines 86-102, 152-175, 231-315, 347-373; line numbers are from before Task 1, so locate the members by name), src/godot-game/game/foundation/camp/cues/CampArtReader.cs (lines 209-250, 282-323, 365-385), src/godot-game/core/camp/guards/GuardGeometry.cs (lines 95-125), src/godot-game/game/content/config/towers.json (`mainAttachments` and `resources.sockets`), src/godot-game/game/foundation/FoundationWorld.tscn (lines 21-32), src/godot-game/tests/verification/Phase07WorldCueTests.cs (lines 433-483, 1078-1087)</read_first>
  <behavior>
    - Scale table: `Of` gives 0.5 for (`main-buildings`, `wood`), (`main-buildings`, `metal-damage-heavy`), (`main-buildings`, `tier-2-defeated`), (`defenses`, `main-3-frame`) and (`world`, `stump`); 0.35 for (`main-buildings`, `chest-closed`), (`main-buildings`, `boxes-rubble`), (`main-buildings`, `fire`), (`main-buildings`, `tier-1-defeated`); 0.625 for (`world`, `berry-base`) and (`world`, `berry-stock-2`); 0.75 for (`guards`, `torso-0`); 1 for (`main-buildings`, `scaffold`), (`defenses`, `wall-3`), (`defenses`, `tower-2`), (`world`, `trunk-oak`), (`world`, `fruit-base`), (`world`, `portal-back`); `Species` gives 0.25 for rabbit and 0.625 for deer; every factor is at least 0.2.
    - Archers: `art.Post` for `main.guard-left` and `main.guard-right` keep x -11 000 and 11 000, now have Height 84 ((48 - 6) x 2, the tower-1 anchor minus its first socket) and Platform `defenses/tower-1` with anchor (22, 48); a tower slot post has no Platform and keeps Height (48 - 6) x 2; the archer drawn above its anchor is 21 x 1.5 / 16 = 1.97 u.
    - Plants: `CampArtLayout.Nodes` for `left.berry.1` at full stock gives the base layer top-left (-178.75, -25), scale 1.25 and bottom on the ground, and `stock.0` top-left (-176.25, -22.5); `left.fruit.1.base` stays at (-352, -208) with scale 2; portal node `right.portal.1.0` stays at (1556, -140) with scale 2.
    - Wildlife: `art.Animal` gives Factor 0.25 for a rabbit and 0.625 for a deer, standing and moving (clip frames); `art.Carcass` gives 0.25 for a rabbit carcass and 0.625 for a deer carcass; an inactive portal's ruin sprite keeps Factor 1; the existing sprite id, offset, flip and clip expectations stay green.
    - Clearing: a Completed clearing's TopPixels is 20 (stump height 20 x 1); an intact clearing's TopPixels is unchanged.
  </behavior>
  <action>
Starts from: Task 1's commit, made by an earlier executor (check with `git log --oneline dev..HEAD`, alone). Task 1
left: `CampArtScale` with the complete factor table (`Of`, `Species`, `Pixels`; nothing outside the main building
uses it yet); `CampArtLayer` with the `Rotation` and `Z` init properties unused so far; `CampArtLayout` with `AddMain`
and `Layers`; `CampArtModel.Compositions`; `CampWorldScene.cs` (the moved `Scene` record, aliased in
`FoundationCampWorld`); `FoundationCampWorld.Sprite` with a `float scale` parameter where every call outside
`ProjectSite` still passes `FoundationSpectator.AuthoredArtScale`; `ProjectSite` drawing the composed layers;
`WorldProportionTests.cs` with the main-building facts; the main repair cue expectation at 337; a draft pull request
to `dev`. Check the method and line counts of `FoundationCampWorld`, `CampArtCatalog` and `CampArtReader` before
editing them. Task 2 changes no Core file and does not touch the specification.

Per CONTEXT decision "Scope" (every drawn world object) and the orchestrator decision to put a tower-1-style platform
under each tier 3 main-building archer (presentation only):

1. `CampArtSprite.cs`: add init property `Factor` (double, default 1, summary: the species scale of the drawn
   sprite). `CampGuardPost.cs`: add init property `Platform` (`CampArtPart?`, null for tower posts; summary: the
   watch platform drawn under a main-building archer).
2. `CampArtModel.cs`: add `MainPlatformTier` (int) and `MainPlatformSocketY` (int). `CampArtReader.ReadTowers` (body
   only): read `mainAttachments.attackProfileTier` into `MainPlatformTier`, and the y of the first socket listed for
   structure `tower-{that tier}` in `resources.sockets` into `MainPlatformSocketY`; a missing tier or socket fails
   with CAMP_CUE_ART. This is the same platform and socket that Core's `GuardGeometry.MainMounts` uses.
3. `CampArtCatalog.cs` (bodies only, no new method):
   - `Post`, main branch: keep x `site.X -/+ 11_000` and facing; Height becomes `(anchor.Y - MainPlatformSocketY) x
     AuthoredArtScale` with the anchor of `tower-{MainPlatformTier}` (84 for the packaged content); set `Platform` to
     `Model.Tiered(kind: "tower", tier: MainPlatformTier, state: "intact", scaffold: false)`. A missing anchor or
     part fails with the existing CAMP_CUE_ROW code. Delete the now unused `MainHeight` constant and any private
     member that loses its last use.
   - `Animal`: both returns carry `Factor = CampArtScale.Species(species)` (a `with` expression). `Carcass`: the
     returned endpoint carries the factor of its parsed species.
   - `TopPixels`, clearing branch: a Completed clearing measures the stump rect height x
     `CampArtScale.Pixels(CampArtScale.Of(Environment, "stump"))`; trees keep `Top x AuthoredArtScale`.
4. `CampArtLayout.cs`: add `Nodes(CampArtModel model, ImmutableArray<string> ids)`: for every map node id (missing
   fails with CAMP_CUE_ART) one layer with the node's part, rotation and z, factor `Of(Environment, node.Part)`, and
   a pivot at the bottom-centre of the first node's rect in map px (the plant's base, the portal's back); top-left
   `x = pivotX x 2 + (node.X - pivotX) x px`, `y = pivotY x 2 + (node.Y - pivotY) x px`, size `rect x px`. With
   factor 1 this equals today's `node x 2`, so the fruit tree and the portal do not move.
5. `FoundationCampWorld.cs`:
   - `DrawNodes` draws `CampArtLayout.Nodes(...)` layers (position, scale, rotation, ZIndex) instead of its own
     arithmetic; `ProjectPlant` and `ProjectPortal` keep calling it.
   - `DrawTree`: the stump sprite uses `Pixels(Of(Environment, "stump"))` for its size, its centring on the trunk
     pivot and its height above the ground. Trunks, leaves, the falling rotation and the tree mark keep factor 1.
   - `DrawCommon`: scale and registration offsets use `Pixels(sprite.Factor)` (feet stay on the ground because the
     registration offset is scaled by the same factor).
   - `ProjectGuard`: the guard sprites and their anchor offsets use `Pixels(Of(Guards, frame.Body))`. When
     `post.Platform` is set, draw its `CampArtLayout.Layers` in a group named `NodeName("Platform", post.Slot)`
     keyed by the platform key, each sprite with `ZIndex = -1` so the archer draws over it, placed at
     `(scene.Local(post.X), Scene.Ground)`. No new drawn key. Inline in `ProjectGuard` (body at most 60 lines).
   - If the file passes 500 lines or 20 methods, move `Group`, `Place`, `Prune` and their `_groups`, `_keys`,
     `_present` state into a new `internal sealed class CampWorldGroups` in `CampWorldGroups.cs` (engine-side,
     thread-checked like today) and call it from the presenter; otherwise do not create that file.
6. `FoundationWorld.tscn`: reshape the placeholder `Building` (shown only where no Main row is drawn) to the composed
   hall's size: polygon and `Roof` points `(-64, 540, -64, 492, 0, 478, 64, 492, 64, 540)`, `Door` polygon
   `(-10, 540, -10, 504, 10, 504, 10, 540)` (8 u wide, eaves 3 u, peak 3.875 u, door 1.25 x 2.25 u). Change
   nothing else in the scene.
7. `WorldProportionTests.cs`: add facts for every behavior bullet; build rows with
   `JsonSerializer.SerializeToElement` (Id, StructureId, TargetId for guards; Id, Species, X, Facing for animals; Id,
   Food, X, Stock for plants; Id, Active for portals) and construct `CampCueSite` rows directly (for `art.Post`, an
   `ImmutableArray<CampCueSite>` holding a Completed tier 3 Main row `main` at x 0 and a Completed tower row
   `left.tower.1` at x -21 000). Keep the existing Phase07WorldCueTests wildlife and guard facts unchanged and green.
8. Commit (git alone), ending with a clean tree, and push the branch (git push alone) so the draft pull request
   shows it.
  </action>
  <verify>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build</automated>
    <automated>dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class KingdomZombies.Phase1.Tests.WorldProportionTests --filter-class KingdomZombies.Phase1.Tests.Phase07WorldCueTests --filter-class KingdomZombies.Phase1.Tests.Phase07GuardTests --no-ansi --progress off</automated>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case phase07.headless.guards,phase07.headless.clearing,phase07.headless.gathering</automated>
  </verify>
  <done>The strict build passes; WorldProportionTests (scale table, archers and platforms, plants, wildlife, stump),
Phase07WorldCueTests and Phase07GuardTests pass; the three headless cases pass with unchanged drawn keys; the change is
committed.</done>
</task>

<task type="auto" tdd="true">
  <name>Task 3: Animal arrow boxes follow the drawn size, and specification amendment 17.3 with its hash cascade</name>
  <files>src/godot-game/core/camp/resources/CampWildlifeResources.cs, src/godot-game/tests/verification/Phase07WildlifeTests.cs, src/godot-game/tests/verification/WorldProportionTests.cs, specs/0.1/initial-spec.md, src/godot-game/game/content/schema/fields-foundation.json, src/godot-game/game/content/schema/fields-items-combat.json, src/godot-game/game/content/packs/text-data.json, src/godot-game/game/content/packs/delivery.json, src/godot-game/game/content/packs/compatibility.json, src/godot-game/game/content/pack-index.json, docs/content/fields.md</files>
  <read_first>src/godot-game/core/camp/resources/CampWildlifeResources.cs (lines 14-25, 74-85), src/godot-game/core/camp/duty/HuntDuty.cs (lines 100-125), src/godot-game/tests/verification/Phase07WildlifeTests.cs (lines 690-810), src/godot-game/tests/verification/WorldProportionTests.cs (as Task 2 left it, to append facts in the same style), specs/0.1/initial-spec.md (lines 1026-1050), src/godot-game/tools/verification/asset-bindings.cjs (lines 1-30, 98-141), .planning/quick/261220-r7k-rig-followups/261220-r7k-SUMMARY.md (the Review section's note on the refreshed hashes)</read_first>
  <precondition>Tasks 1 and 2 are committed on branch feature/261221-lln-world-proportions (`git log --oneline dev..HEAD`, run alone, shows both), the tree is clean, and KZ_GODOT points at the pinned Godot 4.7.2 executable (docs/workflow/setup.md#godot) for the headless hunting case.</precondition>
  <behavior>
    - `CampWildlifeResources.BoxSize("rabbit")` is (HalfWidth 200, Height 400) and `BoxSize("deer")` is (1000, 1600); an unknown species throws `InvalidOperationException` naming it.
    - `Box(world, animal)` is centred on the animal x, rises from the ground contact and uses its species' size.
    - A hunter's shot (aim at the box centre) still hits a rabbit and a deer; a hostile arrow crossing a rabbit's box still does not hit it.
  </behavior>
  <action>
Starts from: Tasks 1 and 2 committed by earlier executors and pushed. Every presentation change is done: the scale
table, the composed main building, archers on platforms, stumps, berry bushes, rabbits, deer and their carcasses at
their factors, and the placeholder building, with WorldProportionTests.cs (namespace `KingdomZombies.Phase1.Tests`,
`[Trait("Tier", "1")]`) holding their facts. Core is unchanged so far, so the animal arrow box is still ±0.25 u by
1 u for both species. A draft pull request to `dev` exists. Task 3 changes no file under
`src/godot-game/game/foundation/**`. Seven of its eleven files (both schemas, text-data, delivery, compatibility,
pack-index and fields.md) change only through the scripted repin of step 5, never by hand.

Per CONTEXT decision "Footprint" (collision follows the drawn size; tests that pin old sizes move to the new sizes):

1. Core `CampWildlifeResources.cs`: replace `AnimalHalfWidthSubunits` and `AnimalHeightSubunits` with named
   constants `RabbitHalfWidthSubunits` 200, `RabbitHeightSubunits` 400, `DeerHalfWidthSubunits` 1000,
   `DeerHeightSubunits` 1600 and `internal static (long HalfWidth, long Height) BoxSize(string species)` (a switch;
   any other species throws `InvalidOperationException` with message `WILDLIFE_SPECIES {species}`; content validation
   admits only the rabbit and deer prey). `Box` uses `BoxSize(animal.Species)`. Rewrite the summaries (sized from the
   drawn animal, specification 17.3). `HuntDuty` and `RunProjectiles` keep calling `Box` unchanged.
2. `Phase07WildlifeTests.cs`: `AnimalAim` aims at the centre of `CampWildlifeResources.Box(world, nearest)` using the
   session's published world (`Phase07CampSeamTests.Root(session).World`), and its summary no longer says the box is
   1 u tall. In `CheckHostileArrow` compare against the rabbit's `BoxSize` height; if the arrow then passes above the
   smaller box at x -14 000, place the rabbit where the arrow's height (from `arrow.At`) lies inside the rabbit box
   and update the `impact.At` bound to the rabbit's new left edge (x minus 200), keeping the test's intent: a hostile
   arrow that crosses a rabbit's box does not hit the rabbit. Add facts for the behavior bullets to
   `WorldProportionTests.cs`.
3. Run the strict build, the focused pure tests and `phase07.headless.hunting` from the verify list, then commit the
   Core and test changes (git alone). The tree must be clean before step 5, because `asset-bindings.cjs --write`
   refuses other dirty files.
4. `specs/0.1/initial-spec.md`: append `### 17.3 Realistic world proportions (2026-12-21, quick 261221-lln)` after
   17.2, in the style of 17.1 and 17.2: "Requested by the creator." Then bullets: **Reference** (the character is
   unchanged, 2 u standing for an adult of about 1.75 m; other objects are drawn at real size, at most about 1.2
   times real for side-view readability; an object within about 10 % keeps its size); **Main building** (the tier 2
   and 3 hall, its construction frames and its rubble are drawn at half their former size, about 8 u wide and 3.9 u
   tall with a door about 2.25 u (2 m) tall standing on the ground line; the chest, crates and campfire are drawn
   separately at 0.35, the chest about 0.8 u wide and 0.75 u tall and inside the 4 u stash reach; the plain
   placeholder building shown where no main building is drawn matches the hall); **Camp archers** (drawn about 2 u
   tall; on a tier 3 main building each archer stands on a watch platform of the tower tier its mount uses, at its
   unchanged post); **Clearings, plants and wildlife** (stumps at half size, berry bushes at 0.625, rabbits and their
   carcasses at 0.25, deer and their carcasses at 0.625; trees, fruit trees, walls, towers, site markers, the
   scaffold and portals keep their size); **Animal arrow boxes** (rabbit 0.4 u wide and 0.4 u tall, deer 2 u wide
   and 1.6 u tall, centred on the animal and standing on the ground; this replaces "An animal's arrow box stays 1 u
   tall" in 17.2; hunters still aim at the middle of the box); **Unchanged** (characters, held items and arrows,
   site positions, guard posts, interaction radii, the stash reach, wall, tower and portal collision and the
   camera). Keep the existing sentences in place (section 17 rule).
5. Hash cascade (r7k precedent; the spec sha256 is pinned as `sourceSha256` in `content/schema/fields-foundation.json`
   and `content/schema/fields-items-combat.json`):
   a. Before editing the spec, save the sha256 and byte size of the spec, both schemas, `packs/text-data.json`,
      `packs/delivery.json` and `packs/compatibility.json` to a scratch JSON under `.local/temp/lln-repin/`.
   b. After the spec edit, set both `sourceSha256` values to the new spec sha256.
   c. With a throwaway Node script in `.local/temp/lln-repin/`, for every changed file replace its old 64-hex sha256
      with the new one in every file under `src/godot-game/game/content/` and `docs/content/` except `pack-index.json`;
      where an object holds the old sha and the old byte size, update the size too. Repeat with the newly changed
      files until a pass changes nothing (r7k: text-data.json took the two schema shas; delivery.json and
      compatibility.json took the text-data sha).
   d. Run `node src/godot-game/tools/asset-pipeline/cases/text-data.cjs --author-documentation`; if it changes
      `docs/content/fields.md` or `text-data.json`, repeat step c for them.
   e. Commit (git alone). Run `node src/godot-game/tools/verification/asset-bindings.cjs --write` (it regenerates
      `pack-index.json` and refuses other dirty files), commit, and delete `.local/temp/lln-repin/`.
6. Run the remaining verify commands (`asset-bindings.cjs --check` and the four cascade cases). End with every change
   committed and a clean tree (`git status --porcelain`, alone, prints nothing), because the rendered run of the final
   verification refuses a dirty tree. Push the branch (git push alone). Stop here: the once-at-end checks, the code
   review, the rendered run and the SUMMARY belong to the final verification section, not to this task.
  </action>
  <verify>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case basic.strict-build</automated>
    <automated>dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class KingdomZombies.Phase1.Tests.Phase07WildlifeTests --filter-class KingdomZombies.Phase1.Tests.WorldProportionTests --filter-class KingdomZombies.Phase1.Tests.Phase07ReviewTests --no-ansi --progress off</automated>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case phase07.headless.hunting</automated>
    <automated>node src/godot-game/tools/verification/asset-bindings.cjs --check</automated>
    <automated>node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.text.catalog,asset-pipeline.text.compatibility</automated>
  </verify>
  <done>The strict build passes; Phase07WildlifeTests, WorldProportionTests and Phase07ReviewTests pass;
`phase07.headless.hunting` passes; specification 17.3 is appended after 17.2; `asset-bindings.cjs --check` prints
`PASS asset-bindings valid=180`; the four cascade cases pass; every change is committed with a `Checks:` line, the
tree is clean and the branch is pushed. (If the test host rejects `--filter-class`, run `node
src/godot-game/tools/game-tests/check.cjs --case basic.pure` instead and record that.)</done>
</task>

</tasks>

<final_verification>
Run once by the orchestrator in its own fresh subagent, after Task 3 and after the orchestrator's code review. It is
not a task for an executor, and it changes no code or content.

**Order around it.** (1) Tasks 1 to 3 are committed and pushed, each by its own executor. (2) The orchestrator itself
reviews the whole branch diff against `dev` with docs/workflow/code-review.md, fixes the findings in new commits, and
writes `.local/review-261221-lln.json` with `revision` (the full id of the reviewed HEAD), `reviewer` and `status`
`clean`. (3) This section runs on that exact committed, clean, reviewed tree.

**Reads.** This plan's context (the measured table and "Kept objects and their recorded reasons"), the task commit
messages and their `Checks:` lines (`git log dev..HEAD`, run alone), docs/workflow/local-testing.md (steps 5 to 8)
and .planning/quick/261220-r7k-rig-followups/261220-r7k-SUMMARY.md (the shape of the Review and Checks sections).

**Precondition (stop and report to the orchestrator if any fails).** `git status --porcelain` (alone) prints
nothing; the review file exists and its `revision` equals `git rev-parse HEAD` (alone); `KZ_GODOT` points at the
pinned Godot 4.7.2 (docs/workflow/setup.md#godot); the desktop is free for 1280x720 game windows. Make no game export
build (no `phase06.packaged`, no full `--tier 2`).

**F1. No-window checks, once, in this order:**
1. `node src/godot-game/tools/game-tests/check.cjs --pr` (4/4)
2. `node src/godot-game/tools/game-tests/check.cjs --group phase07.headless`
3. `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.text.catalog,asset-pipeline.text.compatibility`
4. `node src/godot-game/tools/verification/asset-bindings.cjs --check` (`PASS asset-bindings valid=180`)
5. `node src/godot-game/tools/verification/check.cjs --group docs`
6. `git diff --exit-code dev -- src/godot-game/game/inspection src/godot-game/game/content/config src/godot-game/game/content/packs/main-buildings.json src/godot-game/game/content/packs/defenses.json src/godot-game/game/content/world src/godot-game/game/assets` (run alone; exit 0 means the inspection hub, configs, art packs, map and assets are unchanged)

**F2. Rendered cases, once, on the same clean reviewed commit:**
7. `node src/godot-game/tools/game-tests/check.cjs --case phase07.solo.main,phase07.solo.window,phase07.solo.sites,phase07.solo.repairs,phase07.solo.night,phase06.solo.world --review .local/review-261221-lln.json`

Selected and why: `phase07.solo.main` (hall tiers 1 to 3, chest, tier 3 archers on platforms), `phase07.solo.window`
(main building and stash), `phase07.solo.sites` (trees, stumps, wall frame), `phase07.solo.repairs` (tower archer at
the new scale, scaffold), `phase07.solo.night` (rabbits, deer, carcass, berry bush, portal; no other case captures
the rescaled wildlife and plants) and `phase06.solo.world` (the field world and the placeholder building). Not
selected: the other phase07 solo cases (camp UI, same presenter path as the selected ones) and the LAN rendered cases
(presentation is local and identical on every peer).

**F3. Capture review.** Open every `capture-*.png` of the rendered run (under `.local/runs/game-tests/`) with the
image reader and record per capture: the hall door against the survivor, the chest at knee to hip height inside the
stash reach, archers standing on platforms, stump, bush, rabbit and deer sizes, and nothing floating or sunk.

**F4. Record.** Write `.planning/quick/261221-lln-world-proportions/261221-lln-SUMMARY.md`: the final measured table
(object, old, new, factor), the decisions (hall grounding, scaffold kept, platforms, portal kept, wall 3 and the
fruit tree kept with their recorded reasons, debris pixels left out), the orchestrator's review (revision, reviewer,
findings fixed), the checks table (command, revision, exit, result, invocation; the per-task checks from the
`Checks:` lines plus F1 and F2), the capture observations, a **How to reproduce** section and known gaps. Update the
draft pull request description with the checks and How to reproduce. Commit the SUMMARY alone (a record-only commit
after the rendered run) and push. Do not mark the pull request ready and do not merge; the orchestrator does that
after verification.

**Failure rule.** This section fixes nothing, because any code commit would invalidate the review file. On a
failing check, record the command, exit, report path and failing assertion, stop, and return to the orchestrator. The
orchestrator fixes it in a new commit, reviews that commit and writes a new review file, reruns the failed cases with
`--failed REPORT` (local-testing steps 6 to 8), and then reruns this section for the final selected-set pass.

**Human check.** The creator looks at the recorded captures (main tier 3 with archers, stash, sites, night wildlife)
and accepts the proportions or names a factor to adjust.

**Done.** `--pr` passes 4/4; the `phase07.headless` group, the four cascade cases and the `docs` group pass;
`asset-bindings.cjs --check` prints `PASS asset-bindings valid=180`; the unchanged-files diff exits 0; the six
rendered cases pass their objective checks on the clean reviewed commit and the capture review confirms the new
proportions; SUMMARY.md and the draft pull request description record every result; all work is committed and
pushed.
</final_verification>

<threat_model>
## Trust Boundaries

| Boundary | Description |
|----------|-------------|
| Packaged content to game | The art packs and configs are tracked, hash-pinned files read at start; no new external input |
| Host Core to LAN guests | The animal arrow box is host-side Core logic; guests receive results; drawing is local to each peer |

## STRIDE Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation Plan |
|-----------|----------|-----------|----------|-------------|-----------------|
| T-261221-lln-01 | Tampering | Hash pins of initial-spec.md (schemas, text-data, delivery, compatibility, pack-index) | medium | mitigate | Repin closure in Task 3 step 5, `asset-bindings.cjs --check` (valid=180) and the four asset-pipeline data and text cases |
| T-261221-lln-02 | Denial of service | `CampWildlifeResources.BoxSize` in the host step | low | mitigate | Species come only from validated prey definitions (rabbit, deer); an unknown species fails closed with `WILDLIFE_SPECIES`; pure tests cover both species |
| T-261221-lln-03 | Tampering | LAN peers drawing different sizes | low | accept | Presentation is local and peers are version-locked; snapshots store no art size or animal box, so saves stay compatible |
| T-261221-lln-SC | Tampering | Package installs | low | accept | No npm, pip, NuGet or cargo package is added |
</threat_model>

<verification>
- Strict build with analyzers passes after every task; FoundationCampWorld.cs, CampArtCatalog.cs and CampArtReader.cs
  stay within 500 lines and 20 methods.
- Pure Tier 1: WorldProportionTests, Phase07WorldCueTests, Phase07GuardTests, Phase07ReviewTests and
  Phase07WildlifeTests pass, and `--pr` runs every Tier 1 test once at the end.
- Headless: main-tiers (Task 1), guards, clearing and gathering (Task 2), hunting (Task 3), the whole
  `phase07.headless` group once in the final verification section.
- Hash cascade: `asset-bindings.cjs --check` and the data and text asset-pipeline cases pass (Task 3, and again once
  in the final verification section).
- Code review by the orchestrator after Task 3; then, in the final verification section's own fresh subagent, the
  once-at-end checks and the rendered cases on the committed, clean, reviewed tree, with the agent's capture review
  recorded.
</verification>

<success_criteria>
- Every object in the measured table is drawn at its "New" size, or is kept with the recorded reason.
- The main hall's door is about 2.0 m and the chest sits knee to hip high next to the unchanged survivor.
- Positions, reaches, collision of walls, towers and portals, the camera and the inspection hub are unchanged.
- Animal arrow boxes match the drawn animals and hunting still works.
- Specification 17.3 is recorded and every dependent hash is current.
- All checks listed in the final verification section pass once and are recorded in the SUMMARY and the draft pull
  request.
</success_criteria>

<output>
The final verification section (not a task executor) creates
`.planning/quick/261221-lln-world-proportions/261221-lln-SUMMARY.md` when done.
</output>
