---
phase: quick-261221-lln
plan: 01
subsystem: camp-presentation
tags: [world-proportions, camp-art, main-building, wildlife, archers, specification]
status: complete
requires: [quick-261219-m5e, quick-261220-r7k]
provides:
  - "Engine-free per-object scale table (CampArtScale) and layout (CampArtLayout) for every drawn camp object"
  - "Main building composed from its parts: 8 x 3.875 u hall with a 2.25-2.375 u door on the ground line; chest, crates and fire at prop size"
  - "Camp archers drawn about 2 u tall; tier 3 main-building archers stand on tower-1 watch platforms"
  - "Stumps, berry bushes, rabbits, deer and their carcasses at real size"
  - "Per-species animal arrow boxes in Core; camp archer arrows start at the drawn bow; specification amendment 17.3"
affects:
  - src/godot-game/game/foundation/camp/cues
  - src/godot-game/game/foundation/FoundationWorld.tscn
  - src/godot-game/core/camp
  - src/godot-game/game/content (hash cascade only)
  - specs/0.1/initial-spec.md
tech-stack:
  added: []
  patterns:
    - "Presentation-time scaling through one game-layer factor table; atlases and art packs unchanged"
key-files:
  created:
    - src/godot-game/game/foundation/camp/cues/CampArtScale.cs
    - src/godot-game/game/foundation/camp/cues/CampArtLayer.cs
    - src/godot-game/game/foundation/camp/cues/CampArtLayout.cs
    - src/godot-game/game/foundation/camp/cues/CampWorldScene.cs
    - src/godot-game/game/foundation/camp/cues/CampWorldGroups.cs
    - src/godot-game/tests/verification/WorldProportionTests.cs
  modified:
    - src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs
    - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
    - src/godot-game/game/foundation/camp/cues/CampArtReader.cs
    - src/godot-game/game/foundation/camp/cues/CampArtModel.cs
    - src/godot-game/game/foundation/FoundationWorld.tscn
    - src/godot-game/core/camp/resources/CampWildlifeResources.cs
    - src/godot-game/core/camp/guards/GuardGeometry.cs
    - src/godot-game/core/camp/definitions/CampWorldReader.cs
    - specs/0.1/initial-spec.md
decisions:
  - "The 2 u character (about 1.75 m) is the fixed reference; other objects are drawn at real size, at most about 1.2 times real; within about 10 % keeps its size"
  - "The main building is composed from its parts and stands on the ground line (the authored 10 art px facade set-back is dropped)"
  - "Wall 3, the fruit tree, the portal and the scaffold overlay keep their size, with recorded reasons"
  - "Tier 3 main-building archers stand on a tower-1 watch platform drawn behind every other camp sprite"
  - "A deer's arrow box is 1.5 u tall, below the 1.6 u release height, so level shots still fly over animals"
  - "Camp archer arrows start at the drawn 0.75-scale bow (Core GuardGeometry.DrawnArcherScale)"
metrics:
  completed: 2026-12-21
actuals:
  tokens: 30200
  tasks: 3
  commits: 18
plan_head_before: 65b98bd8dbb7b625d5180eca5a517f91e2e31bf3
plan_head_after: 8862f73953904b218e8a91993e219ae47c1b0ea1
---

# Quick Task 261221-lln: realistic world proportions Summary

Every drawn world object is now sized against the unchanged 2 u survivor (about 1.75 m, so 1 u is about 0.875 m). The main hall shrinks to half size, with a door about 2 m tall, and stands on the ground line. The chest, crates and campfire are drawn at prop size (0.35), and the chest stands knee to hip high inside the 4 u stash reach. Camp archers are drawn about 2 u tall. On a tier 3 main building they stand on tower-1 watch platforms. Stumps, berry bushes, rabbits, deer and their carcasses are drawn at real size. Animal arrow boxes follow the drawn animals. Specification amendment 17.3 records all of this. The steps and the full measurement notes are in the [plan](261221-lln-PLAN.md), and the decisions in the [context](261221-lln-CONTEXT.md).

Scaling happens at presentation time through one table (`CampArtScale`). No atlas is regenerated and no art pack, config, map or inspection-hub file changes. Site positions, guard posts, interaction radii, the stash reach, wall, tower and portal collision, the camera and the drawn evidence keys are unchanged.

## Measured before and after

1 u = 16 world px = 0.875 m. The factor multiplies the former 2 world px per art px; 1 means unchanged.

| Object | Before (u) | Factor | After (u / m) |
| --- | --- | --- | --- |
| Survivor, zombies, corpses, held items, arrows | 2.0 (reference) | keep | unchanged |
| Main hall facade, tier 2/3 | 16 x 7.75, door 4.5-4.75, floating 1.25 above the ground | 0.5 | 8 x 3.875 (7.0 x 3.4 m), door 2.25 wood / 2.375 metal (1.97-2.08 m), on the ground line |
| Chest `chest-closed` | 2.38 x 2.12, centre +7.7 (outside the 4 u reach) | 0.35 | 0.83 x 0.74 (0.73 x 0.65 m), centre +3.84 |
| Crates `boxes` and damage states | 3.5 x 2.38 | 0.35 | 1.23 x 0.83 |
| Campfire `fire` | 3.75 x 1.5 | 0.35 | 1.31 x 0.53 |
| Main construction frames `main-1..3-frame` | 20 x 11 | 0.5 | 10 x 5.5 |
| Main rubble, tier 2/3 | 15.3 x 2.6 | 0.5 | 7.6 x 1.3 |
| Main rubble, tier 1 | 7.1 x 2.6 (baked canvas) | 0.35 | `boxes-rubble` drawn where the crates stood, about 1.23 x 0.7 (IN-01) |
| Scaffold overlay | 3.75 x 2.0 | keep | unchanged |
| Walls 1/2/3, towers 1/2/3, site markers | 3.9 / 4.9 / 6 tall; 5.5 / 8 / 10 tall | keep | unchanged |
| Camp archers | 2.62 tall (2.3 m) | 0.75 | 1.97 (1.72 m) |
| Tier 3 main archer posts | archer 6 u up with nothing under it | platform | tower-1 platform at the unchanged ±11 u post, archer 5.25 u up on its deck |
| Oak, birch trees | 18.5 / 16.75 tall | keep | unchanged |
| Stump | 3.1 x 2.0 | 0.5 | 1.56 x 1.0 |
| Berry bush | 3.75 x 2.38 | 0.625 | 2.34 x 1.48 (scaled about its base) |
| Fruit tree | 9.1 x 10 | keep | unchanged |
| Portal | 5.6 x 8.4 | keep | unchanged |
| Rabbit (living and carcass) | 1.25 x 1.75; carcass 2.0 x 0.62 | 0.25 | 0.31 x 0.44; carcass 0.5 x 0.16 |
| Deer (living and carcass) | eat 4.5 x 2.5, run about 3.9 tall; carcass 3.4 x 1.25 | 0.625 | eat 2.8 x 1.56, run about 2.4; carcass 2.1 x 0.78 |
| Animal arrow box (Core) | both ±0.25 x 1.0 | per species | rabbit ±0.2 x 0.4; deer ±1.0 x 1.5 (the plan said 1.6; see CR-01) |
| Camp archer arrow start (Core) | 1.375 above the feet, 1.5 ahead | 0.75 | 1.03 above the feet, 1.125 ahead (WR-01) |
| Placeholder `Building` (non-camp worlds) | 6 wide, peak 4, door 1 x 1.5 | reshape | 8 wide, eaves 3, peak 3.875, door 1.25 x 2.25 |

### Kept objects and their reasons

- **Wall 3 (6 u, 5.25 m):** kept by a recorded exemption. It is a metal-reinforced fortified perimeter wall (about 4.5-5 m real), not a palisade, so 5.25 m is within 1.2 times real. Keeping it also keeps the three wall tiers rising visibly. Its collision does not depend on the drawing.
- **Fruit tree (10 u, 8.75 m):** kept. A standard fruit tree grows 6-9 m. The drawing is about 4 % over the 8.4 m cap, inside the 10 % rule.
- **Portal:** kept. It is a fantasy object with no real size, and its `projectileRect` stays (orchestrator decision).
- **Scaffold overlay:** kept. One braced bay of about 3.3 x 1.75 m is real size (planner decision).
- **Walls 1 and 2, towers 1 to 3, oak and birch trees, site markers, the tree mark, characters, held items and arrows:** kept. Each is within its real range, or is a ground marker or cue icon.

Other decisions:
- **Hall grounding:** the hall is composed from its parts and stands on the ground line. The baked image drew it 1.25 u above the walking line.
- **Debris pixels:** the composed damaged states leave out up to 35 debris pixels near the crates. The destroyed tier 2/3 states keep their baked image.
- **Platforms:** tier 3 main archers get a tower-1 watch platform as a drawing only. It has no collision.

## Deviations from Plan

1. **[Rule 1 - Bug] Phase07HuntTests moved to the resized boxes** (1564f95f). Task 3 resized the animal boxes but did not update Phase07HuntTests, which failed on the branch until the review fix. The hunter now aims at 750 (the middle of the 1.5 u deer box), and the touching neighbours stand at the new half-widths.
2. **Core camp archer release at 0.75** (19b47318, review WR-01). The plan changed only presentation for the archers. Drawing them at 0.75 moved the bow away from where Core starts their arrows. Core now scales the DT-11 projectile origin by `GuardGeometry.DrawnArcherScale = 0.75`, so tower and main archers release 1.03 u above their feet and 1.125 u ahead. Spec 17.3 records it.
3. **Deer box 1.5 u instead of 1.6 u** (bb3db47d, review CR-01). A 1.6 u box equals the character release height. Because the box edges count, every level friendly shot would have hit a deer.
4. **Prey closed at content load** (5379c4a1, review WR-02). `CampWorldReader.ReadPrey` rejects any prey other than rabbit or deer.
5. **Platform draw order** (f586a499, found by the first capture review). The plan put the platform sprites at z -1 so the archer would draw over them. That put them behind the opaque `Sky` ColorRect, so they were invisible. The platform group is now the camp root's first child at z 0, behind every other camp sprite and in front of the sky.
6. **`CampWorldGroups` extracted** (53ea258e, as the plan allowed). `FoundationCampWorld` would have passed 500 lines.

## Review

- **Initial review** (gsd-code-reviewer, standard depth, `git diff dev...HEAD` at 5d0e6685, 24 files). Findings: 1 critical, 4 warnings and 5 info. Record: [261221-lln-REVIEW.md](261221-lln-REVIEW.md).
- **Fixes** (gsd-code-fixer, head d966afb2):
  - CR-01: deer box 1.5 u, plus a fact that level shots fly over a deer and descending shots strike it (bb3db47d, 1564f95f).
  - WR-01 and WR-03: Core archer release at the drawn bow, plus a fact that compares the drawn bow with `GuardGeometry.Release` for every mount (19b47318).
  - WR-02: prey closed at load (5379c4a1).
  - IN-01: tier 1 rubble where its crates stood (c1246a4a).
  - IN-03: fact renamed (3b91e18a).
  - Spec 17.3 updated and the hashes repinned (58ed8e04, d966afb2).
- **Re-review** (5d0e6685..d966afb2): clean. No blocker or warning is open. Three new info notes (IN-06 to IN-08) are recorded as known gaps. WR-04, IN-02, IN-04 and IN-05 stayed open by decision.
- **Capture-review fix:** the first final verification (at b99c88b6) found the tier 3 main archers' platforms invisible: z -1 put them behind the opaque Sky. Fix f586a499 draws the platform group at z 0 as the camp root's first child. The orchestrator reviewed the fix (clean, 8862f739), and the review file `.local/review-261221-lln.json` names revision `8862f73953904b218e8a91993e219ae47c1b0ea1`, status `clean`.
- **WR-04 (platform over the berry bushes and the fruit-tree edge):** judged in the second capture review (below). It reads acceptably and is accepted; the creator can still adjust it.

## Checks

All commands run from the checkout root with `KZ_GODOT` set to the pinned Godot 4.7.2 (`Godot_v4.7.2-stable_mono_win64.exe`). No export or packaged build was made.

### Final verification (second run, the one of record)

Revision `8862f739` (code head f586a499; 8862f739 adds only the review record), clean tree.

| Check | Command | Exit | Result | Run |
| --- | --- | --- | --- | --- |
| F1.1 Pull-request set | `node src/godot-game/tools/game-tests/check.cjs --pr` | 0 | PASS 4/4 | ade869cd |
| F1.2 Camp headless group | `... check.cjs --group phase07.headless` | 0 | PASS 15/15 | b2fd7db7 |
| F1.3 Hash-cascade cases | `... check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.text.catalog,asset-pipeline.text.compatibility` | 0 | PASS 4/4 | ec829e2b |
| F1.4 Asset bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` | 0 | PASS asset-bindings valid=180 | - |
| F1.5 Docs group | `node src/godot-game/tools/verification/check.cjs --group docs` | 0 | PASS 40/40 | eaeb2a4c |
| F1.6 Unchanged files | `git diff --exit-code dev -- src/godot-game/game/inspection src/godot-game/game/content/config src/godot-game/game/content/packs/main-buildings.json src/godot-game/game/content/packs/defenses.json src/godot-game/game/content/world src/godot-game/game/assets` | 0 | no difference | - |
| F2 Rendered cases | `... check.cjs --case phase07.solo.main,phase07.solo.window,phase07.solo.sites,phase07.solo.repairs,phase07.solo.night,phase06.solo.world --review .local/review-261221-lln.json` | 0 | PASS 6/6 objective checks (clean tree, review revision matched) | 229b35f7 |
| F3 Capture review | 19 `draw-*.png` captures opened | - | PASS (below) | 229b35f7 |

### First final-verification attempt (superseded)

Revision `b99c88b6`. F1 passed: `--pr` 4/4 (74ac7e7b), `phase07.headless` 15/15 (5316d8bf), cascade 4/4 (90d374fe), asset-bindings valid=180, docs 40/40, and the unchanged-files diff was empty. F2 passed 6/6 (649ad3a9). **F3 failed:** in `draw-main-tier3-14.png` the tier 3 main archers stood in the air with no visible platform under them, because the platform sprites at z -1 were drawn behind the opaque Sky. The fix f586a499 was reviewed, and the whole selected set was then run again (the table above). Everything else in that capture review already looked right.

### Per-task and review-fix checks (from the commits' `Checks:` lines)

| Commit | Checks |
| --- | --- |
| a17038ed Task 1 | `basic.strict-build` PASS 1/1; WorldProportionTests + Phase07WorldCueTests + Phase07ReviewTests PASS 42/42; `phase07.headless.main-tiers` PASS 1/1 |
| 53ea258e Task 2 | `basic.strict-build` PASS 1/1; WorldProportionTests + Phase07WorldCueTests + Phase07GuardTests PASS 52/52; `phase07.headless.guards,clearing,gathering` PASS 3/3 |
| 6f69e9f4 Task 3 (Core) | `basic.strict-build` PASS 1/1 (9bbb7392); Phase07WildlifeTests + WorldProportionTests + Phase07ReviewTests PASS 46/46; `phase07.headless.hunting` PASS 1/1 (12f9da8f) |
| e7d373ca, 5d0e6685 Task 3 (spec, repin) | repin stable after its second pass; `asset-bindings.cjs --check` PASS valid=180; four cascade cases PASS 4/4 (34b64795) |
| bb3db47d, 1564f95f, 5379c4a1, 19b47318, c1246a4a, 3b91e18a | WorldProportionTests 16/16, Phase07WildlifeTests 19/19, Phase07HuntTests 11/11, Phase07CampDefinitionsTests 15/15, Phase07GuardTests 18/18, Phase07AttachmentTests 8/8, Phase07WorldCueTests 23/23, BuildingPresentationTests 17/17; every Phase06*/Phase07* class passes |
| 58ed8e04, d966afb2 (review repin) | `asset-bindings.cjs --check` PASS valid=180; `basic.strict-build` PASS; `phase07.headless.hunting,guards,main-tiers` PASS 3/3; four cascade cases PASS 4/4 |
| f586a499 (platform draw order) | `basic.strict-build` PASS 1/1 |

## Capture observations (second run, 229b35f7)

Measured at zoom 2.5 (40 screen px per u; the ground line is at screen y 540).

- **Main tier 3 (`draw-main-tier3-14`, `draw-main-repair-15`):** both tier 3 main archers now stand on visible tower-1 watch platforms at ±11 u: a braced wooden trestle with a palisade deck. Each archer stands on the deck, about 2 u tall. The hall is about 8 u wide and stands on the ground line. Its door opening is about 2.375 u tall, a little taller than the survivor next to it (about 2.05 u). The chest at the hall's right is knee to hip high (about 0.75 u), and the crates and the fire are at prop size. These captures show the scene dimmed behind the camp panel.
- **WR-04 (platforms over the bushes):** the berry bush is drawn in front of the platform's legs. The left platform stands clear of the fruit tree's trunk. The right platform's deck and archer overlap the edge of the fruit-tree crown, and the tree draws in front of them. It reads as a watch platform standing behind the bushes, which is acceptable for a side view. Characters and bushes stay in front, and nothing hides the archer. Accepted. The creator may still ask for a narrower platform.
- **Main tier 1 and the camp windows (`draw-main-status-13`, `draw-window-*`):** crates, fire and chest at prop size on the ground. The chest's centre is about 3.84 u right of the main x, and the survivor stands about 2 u tall beside the crates. The gold bracket in `draw-window-stash-1` is the stash window's slot cursor, not a world object.
- **Sites (`draw-sites-frame-8`, `draw-sites-completed-9`, `draw-sites-panel-7`):** wall and tower frames and site markers are unchanged. The fruit tree stands about 10 u tall. The berry bush is about 2.3 x 1.5 u with its base on the ground, and a gatherer stands at it at full height.
- **Repairs (`draw-repairs-progress-10`, `-ruin-11`, `-tower-12`):** the tower-1 archer stands on its deck about 2 u tall, about the survivors' height. Its arrow in flight leaves near the drawn bow. The scaffold and the wall ruin are unchanged.
- **Night (`draw-night-carcass-16`, `-cue-17`, `-portal-18`):** the deer carcass is about 2.05 x 0.75 u. Living rabbits are about 0.3 u (sitting) to 0.45 u (running). Bushes are about 2.3 x 1.5 u. Everything rests on the ground line. The inactive portal ruin keeps its size.
- **Field world (`draw-world-walked-1`):** the placeholder building is 8 u wide, with eaves at 3 u, the peak at about 3.9 u and a door of about 1.25 x 2.25 u. The survivor and zombies (about 2 u) beside it are shorter than the door.
- Nothing floats or sinks in any capture.

## Full test runs

The creator then asked for every non-window and every window check. The [full test runs](261221-lln-FULL-TESTS.md) record lists the results, the five test tool defects found and their fixes. No game code changed.

## Known gaps

- **IN-05:** the inspection hub previews (`BuildingPreview`, `WorldPreview`, `ScaleComparison.tscn`) still show the old proportions. The hub was left out of scope on purpose. Follow-up: drive the hub previews from `CampArtScale` and `CampArtLayout`.
- **IN-06:** `AnimalBox_LevelShotFliesOverADeer` checks that the descending shot hits some wildlife, not specifically the deer.
- **IN-07:** Core's `GuardGeometry.DrawnArcherScale` (0.75m) and the presentation's `CampArtScale.Archer` (0.75) are separate literals. Only `Archers_DrawnBowIsCoreRelease` keeps them equal.
- **IN-08 (existed before this task):** Core picks a side archer's release direction from the tower centre, while the drawing faces from the archer's own x. A target between the two shows the arrow on the far side.
- **IN-04:** the chest's right half extends past the 4 u stash reach, though its centre is inside.
- **No stump or living deer on screen:** the clearing with a stump is at -50 u, outside every selected capture, and the night captures show a deer carcass but no living deer. The stump and the living deer factors are covered by WorldProportionTests and the headless clearing and hunting cases only.
- **No unobstructed tier 3 capture:** the tier 3 main building and its platforms are captured only behind the dimmed camp panel.

## How to reproduce

1. Check out `feature/261221-lln-world-proportions` (code head `f586a499`, reviewed revision `8862f739`). Set `KZ_GODOT` to the pinned Godot 4.7.2 executable as [setup](../../../docs/workflow/setup.md#godot) describes. Keep the desktop free for 1280x720 game windows.
2. No-window checks, from the checkout root:
   - `node src/godot-game/tools/game-tests/check.cjs --pr`, expect PASS 4/4
   - `node src/godot-game/tools/game-tests/check.cjs --group phase07.headless`, expect PASS 15/15
   - `node src/godot-game/tools/game-tests/check.cjs --case asset-pipeline.data.foundation,asset-pipeline.data.items-combat,asset-pipeline.text.catalog,asset-pipeline.text.compatibility`, expect PASS 4/4
   - `node src/godot-game/tools/verification/asset-bindings.cjs --check`, expect `PASS asset-bindings valid=180`
   - `node src/godot-game/tools/verification/check.cjs --group docs`, expect PASS 40/40
   - `git diff --exit-code dev -- src/godot-game/game/inspection src/godot-game/game/content/config src/godot-game/game/content/packs/main-buildings.json src/godot-game/game/content/packs/defenses.json src/godot-game/game/content/world src/godot-game/game/assets`, expect exit 0
3. Focused pure tests: set `PHASE1_ROOT` to the checkout root, then run `dotnet src/godot-game/tests/verification/bin/Debug/net10.0/KingdomZombies.Phase1.Tests.dll --filter-class KingdomZombies.Phase1.Tests.WorldProportionTests --no-ansi --progress off` after a strict build. Expect 16/16.
4. Rendered cases: write a review file whose `revision` is the full id of `git rev-parse HEAD` and whose `status` is `clean`. Then run `node src/godot-game/tools/game-tests/check.cjs --case phase07.solo.main,phase07.solo.window,phase07.solo.sites,phase07.solo.repairs,phase07.solo.night,phase06.solo.world --review FILE` and expect PASS 6/6. The captures land under `.local/runs/game-tests/<run>/<child>/solo/draw-*.png`.
5. Look at `draw-main-tier3-14.png`: the archers stand on wooden platforms at both sides of the hall, the hall door is a little taller than the survivor, and the chest stands knee to hip high. `draw-night-carcass-16.png` shows the deer carcass, a rabbit and a berry bush at real size. `draw-world-walked-1.png` shows the placeholder building matching the hall.

## Self-Check: PASSED

- The created files listed in key-files exist on the branch. Every commit hash cited above is an ancestor of `8862f739`.
- The F1, F2 and F3 results above come from this run's reports (ade869cd, b2fd7db7, ec829e2b, eaeb2a4c, 229b35f7).
