---
phase: quick-261221-lln-world-proportions
verified: 2026-12-21T18:55:00Z
status: human_needed
score: 8/9 must-haves verified
covered_files:
  - ".planning/quick/261221-lln-world-proportions/261221-lln-PLAN.md"
  - ".planning/quick/261221-lln-world-proportions/261221-lln-SUMMARY.md"
  - "specs/0.1/initial-spec.md"
  - "src/godot-game/core/camp/definitions/CampWorldReader.cs"
  - "src/godot-game/core/camp/guards/GuardGeometry.cs"
  - "src/godot-game/core/camp/resources/CampWildlifeResources.cs"
  - "src/godot-game/game/foundation/FoundationWorld.tscn"
  - "src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs"
  - "src/godot-game/game/foundation/camp/cues/CampArtLayer.cs"
  - "src/godot-game/game/foundation/camp/cues/CampArtLayout.cs"
  - "src/godot-game/game/foundation/camp/cues/CampArtModel.cs"
  - "src/godot-game/game/foundation/camp/cues/CampArtReader.cs"
  - "src/godot-game/game/foundation/camp/cues/CampArtScale.cs"
  - "src/godot-game/game/foundation/camp/cues/CampArtSprite.cs"
  - "src/godot-game/game/foundation/camp/cues/CampGuardPost.cs"
  - "src/godot-game/game/foundation/camp/cues/CampWorldGroups.cs"
  - "src/godot-game/game/foundation/camp/cues/CampWorldScene.cs"
  - "src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs"
  - "src/godot-game/tests/verification/WorldProportionTests.cs"
covered_digest: "v4:sha256:9d52e59669add841d7c7fbd38d1ce4e46f24900d4d1939522e563f2f3ca788ed"
behavior_unverified: 0
overrides_applied: 0
human_verification:
  - test: "Accept or reject the deer arrow-box height deviation: the must-have says a deer box 2 u wide and 1.6 u tall; the code (CampWildlifeResources.DeerHeightSubunits = 1500) and spec 17.3 use 1.5 u"
    expected: "Creator accepts 1.5 u (review CR-01: a 1.6 u box equals the 1.6 u character release height, so with inclusive box edges every level friendly shot would hit a deer). If accepted, add the suggested override to this file's frontmatter; if rejected, a change back to 1.6 u needs a different fix for the level-shot problem"
    why_human: "Intentional, documented deviation from the literal must-have; only the creator can accept a change to the planned contract"
  - test: "Look at the recorded captures under .local/runs/game-tests/229b35f7-d68d-4bb3-83bc-eeca13c52b66/ (draw-main-tier3-14, draw-main-status-13, draw-window-stash-1, draw-sites-completed-9, draw-repairs-tower-12, draw-night-carcass-16, draw-world-walked-1)"
    expected: "Hall door a little taller than the survivor, chest knee-to-hip high, archers about survivor height standing on platforms, bush/rabbit/deer carcass at real size, nothing floating; creator accepts the proportions or names a factor to change (plan 'Human check')"
    why_human: "Visual proportion judgment; the plan itself requires creator acceptance"
  - test: "Open a tier 3 main building in the running game with no camp panel open"
    expected: "Both tower-1 watch platforms at +/-11 u are clearly visible under the archers; the platform overlapping the berry bushes and the right fruit-tree crown (WR-04) reads acceptably"
    why_human: "The only tier 3 captures (draw-main-tier3-14, draw-main-repair-15) show the hall and platforms dimmed behind the camp panel; no unobstructed capture exists"
---

# Quick Task 261221-lln: Realistic world proportions - Verification Report

**Task goal:** Make world proportions realistic: the main building and the chest near it were many times bigger than the character. Measure all world objects and rescale them to real-world proportions (character is the reference; real ratios with up to about 1.2x stylizing; footprints follow the art; every world object in scope).
**Verified:** 2026-12-21T18:55:00Z
**Checkout:** D:/GitWorktrees/KingdomZombies/kz-261221-lln-world-proportions, branch feature/261221-lln-world-proportions, HEAD cf390723 (code head f586a499; 8862f739..HEAD changes only the SUMMARY)
**Status:** human_needed
**Re-verification:** No - initial verification

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
| --- | --- | --- | --- |
| 1 | Tier 2/3 hall drawn 8 u x 3.875 u on the ground line, door 2.25 u (wood) / 2.375 u (metal) | VERIFIED | `CampArtScale.Hall = 0.5`; `CampArtLayout.AddMain` composes facade/crates/fire/chest with `y = -height`; `ProjectSite` draws every `CampArtLayout.Layers` layer. Facts `MainBuilding_Facade_StandsOnTheGroundAtHallScale` (128 x 62 world px, bottom 0) and `MainBuilding_Door_IsAboutTwoMetres` pass. Capture draw-main-tier3-14: hall about 315 px (7.9 u) wide at 40 px/u on the ground line |
| 2 | Chest at 0.35, about 0.83 x 0.74 u, centre 3.84 u inside the 4 u reach; crates and fire at the same prop scale | VERIFIED | `CampArtScale.Prop = 0.35`; facts `MainBuilding_Props_StandOnTheGroundAtPropScale` (chest 16.1 x 13.3 world px, every prop scale 0.7, bottom 0) and `MainBuilding_Chest_IsInsideTheStashReach` (centre 61.5 px = 3.84 u <= 4000 subunits, tiers 1-3). Capture draw-main-status-13 shows the chest about 0.75 u right of the hall centre line at +3.8 u |
| 3 | Main frames and main rubble at hall scale; walls, towers, markers, scaffold, trees, fruit trees, portals keep size, within 1.2x or by recorded exemption | VERIFIED | `CampArtScale.Of`: defenses `main-*` and main-buildings `tier-2-/tier-3-*` give 0.5, everything else 1. `Scale_Table_GivesEachPartItsFactor` and `TopPixels_MeasuresTheTallestDrawnLayer` (frame 88, tier-3 rubble 88, walls/towers at x2) pass. Exemptions (wall 3, fruit tree, portal, scaffold) recorded in PLAN "Kept objects" and SUMMARY "Kept objects and their reasons" |
| 4 | Camp archers about 2 u tall; tier 3 main archers on a tower-1 platform at the unchanged +/-11 u post, at the tower-1 socket height Core releases from | VERIFIED | `CampArtScale.Archer = 0.75`; `CampArtCatalog.Post` main branch sets `Platform` = tower tier `MainPlatformTier` and height `(anchor.Y - MainPlatformSocketY) x 2`; `ProjectGuard` draws the platform layers. `Archers_DrawnBowIsCoreRelease` passes: archer 1.97 u, post x +/-11 000, platform `defenses/tower-1` anchor (22, 48), drawn bow within 1 world px of `GuardGeometry.Release` for main and tower mounts. Capture draw-repairs-tower-12: tower archer about survivor height on the deck |
| 5 | Stumps 0.5, berry bushes 0.625 about their base, rabbits/carcasses 0.25, deer/carcasses 0.625, feet or base on the ground | VERIFIED | `DrawTree` stump uses `Pixels(Of(Environment,"stump"))` with `y = -height`; `DrawNodes` uses `CampArtLayout.Nodes` (pivot at base); `DrawCommon` scales sprite and registration offset by `sprite.Factor`; `Animal`/`Carcass` set `Factor = Species(...)`. Facts `Plants_ScaleAboutTheirBase`, `Wildlife_CarriesItsSpeciesFactor`, `Clearing_StumpTopFollowsItsFactor` pass. Capture draw-night-carcass-16: deer carcass about 2 u long, rabbit small, bush about 2.4 x 1.5 u, all on the ground line |
| 6 | Animal arrow box follows drawn size: rabbit 0.4 x 0.4 u, deer 2 u wide and 1.6 u tall; hunters aim at box centre and hit | UNCERTAIN (deviation, human decision) | Rabbit 200/400 and deer half-width 1000 match. Deer height is **1500 (1.5 u), not 1.6 u** (`CampWildlifeResources.DeerHeightSubunits`), an intentional review fix (CR-01, commit bb3db47d) recorded in spec 17.3 and the SUMMARY deviations. `Box` uses `BoxSize(animal.Species)`; `HuntDuty` aims at the box centre; `RunProjectiles` calls `Box`. `AnimalBox_ShotAtBoxCentre_Hits`, `AnimalBox_LevelShotFliesOverADeer`, Phase07HuntTests and `phase07.headless.hunting` pass. The intent (box follows the drawn deer, eat pose 1.56 u) holds; the literal number does not. No override exists; see Human Verification 1 |
| 7 | No site x, guard post x, interaction radius, collision rect, stash reach, camera value or inspection-hub file changes; drawn keys `{id}:{part}` unchanged | VERIFIED | `git diff --exit-code dev...HEAD` over inspection, content/config, main-buildings/defenses/guards/common/camp-access/main-assemblies packs, content/world, assets, foundation/hud and BuildingPresentationTests.cs: exit 0, no output. `_drawn` entries in FoundationCampWorld unchanged (platform adds none). Stash reach asserted 4000 in tests |
| 8 | Spec amendment 17.3 recorded and every hash depending on initial-spec.md refreshed | VERIFIED | `### 17.3 Realistic world proportions` appended after 17.2. Spec sha256 f63c8ed5... equals `sourceSha256` in fields-foundation.json and fields-items-combat.json; the old dev sha f730a55d... occurs nowhere in the checkout; `asset-bindings.cjs --check` re-run here: `PASS asset-bindings valid=180` |
| 9 | PR checks, camp headless group, cascade cases and selected rendered cases pass once at the end; capture review confirms the proportions | VERIFIED | Reports at revision 8862f739, clean tree: ade869cd `--pr` 4/4 pass; b2fd7db7 `phase07.headless` 15/15 pass; ec829e2b cascade 4/4 pass; verification/eaeb2a4c docs pass; 229b35f7 rendered 6/6 pass with review revision matched. Verifier opened 6 captures and confirms the SUMMARY observations. Creator acceptance is still open (Human Verification 2) |

**Score:** 8/9 truths verified (0 present, behavior-unverified; 1 uncertain pending a human decision)

### Required Artifacts

| Artifact | Expected | Status | Details |
| --- | --- | --- | --- |
| `game/foundation/camp/cues/CampArtScale.cs` | Engine-free factor table | VERIFIED | 90 lines; Hall/Prop/Archer/Stump/Bush/Rabbit/Deer, `Of`, `Species`, `Pixels`; used by CampArtLayout, CampArtCatalog, FoundationCampWorld |
| `game/foundation/camp/cues/CampArtLayout.cs` | Main composition, layers, map-node layers | VERIFIED | `AddMain` reads `sourceComposition`; `Layers`, `Nodes`; called from CampArtReader, CampArtCatalog, FoundationCampWorld |
| `game/foundation/camp/cues/CampArtLayer.cs` | One drawn layer | VERIFIED | Record with Scale, Rotation, Z; consumed by every draw path |
| `game/foundation/camp/cues/CampWorldScene.cs` | Moved Scene record | VERIFIED | Aliased in FoundationCampWorld (455 lines) |
| `tests/verification/WorldProportionTests.cs` | Tier 1 proofs | VERIFIED | 527 lines, 16 facts, all pass in this run |
| `core/camp/resources/CampWildlifeResources.cs` | Per-species box | VERIFIED | `BoxSize` switch, fails closed with WILDLIFE_SPECIES |
| `specs/0.1/initial-spec.md` | Amendment 17.3 | VERIFIED | Section present with Reference, Main building, Camp archers, Clearings/plants/wildlife, Animal arrow boxes, Unchanged |

### Key Link Verification

| From | To | Via | Status | Details |
| --- | --- | --- | --- | --- |
| FoundationCampWorld.ProjectSite | CampArtLayout.Layers | foreach layer -> Sprite | WIRED | Also used for the platform in ProjectGuard; DrawNodes uses CampArtLayout.Nodes |
| CampArtReader.ReadMain | CampArtLayout.AddMain | call after AddTier | WIRED | Line 200 |
| CampArtCatalog.TopPixels | CampArtLayout.Layers | max layer height | WIRED | Facts pin 62/14/88/11 |
| CampWildlifeResources.Box | RunProjectiles / HuntDuty | `BoxSize(animal.Species)` | WIRED | RunProjectiles.cs:262, HuntDuty.cs:116 (aims at box centre) |
| fields-*.json sourceSha256 | initial-spec.md | sha256 | WIRED | Both equal f63c8ed5... |

### Data-Flow Trace (Level 4)

| Artifact | Data | Source | Real data | Status |
| --- | --- | --- | --- | --- |
| CampArtLayout.AddMain | facade/crates/fire/chest positions | packaged main-buildings.json `sourceComposition` and atlas rects | Yes (Packaged() in tests; rendered run) | FLOWING |
| CampArtCatalog.Post platform | tower tier and socket y | towers.json `mainAttachments.attackProfileTier`, `resources.sockets` | Yes | FLOWING |
| Sprite factor | species | Wildlife row `Species`, carcass loot id | Yes | FLOWING |

### Behavioral Spot-Checks

| Behavior | Command | Result | Status |
| --- | --- | --- | --- |
| Proportion, cue, wildlife, hunt, guard facts | `dotnet .../KingdomZombies.Phase1.Tests.dll --filter-class WorldProportionTests --filter-class Phase07WorldCueTests --filter-class Phase07WildlifeTests --filter-class Phase07HuntTests --filter-class Phase07GuardTests` (DLL built 18:37, after code head f586a499) | 87/87 passed | PASS |
| Hash cascade | `node src/godot-game/tools/verification/asset-bindings.cjs --check` | PASS asset-bindings valid=180 | PASS |
| Protected files unchanged | `git diff --exit-code dev...HEAD -- <inspection, config, art packs, world, assets, hud, ...>` | exit 0 | PASS |
| Rendered cases | not rerun (instruction); report 229b35f7 read | status pass, 6/6, revision 8862f739, clean | PASS |

### Probe Execution

Not applicable: the task declares no probes.

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
| --- | --- | --- | --- | --- |
| QUICK-261221-LLN | 261221-lln-PLAN.md | Realistic world proportions (quick task) | SATISFIED, except the deer box height deviation awaiting acceptance | Truths 1-9 above |

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
| --- | --- | --- | --- | --- |
| (all changed code files) | - | TBD/FIXME/XXX/TODO/HACK | none found | - |
| core/camp/guards/GuardGeometry.cs | 34 | Core archer release offset scaled by `DrawnArcherScale = 0.75`, a change to Core gameplay geometry beyond the plan (plan said Task 2 changes no Core file) | Info | Documented in spec 17.3 and SUMMARY deviation 2; proven equal to the drawn bow by `Archers_DrawnBowIsCoreRelease` |
| GuardGeometry.DrawnArcherScale / CampArtScale.Archer | - | Two separate 0.75 literals (IN-07) | Info | Held equal only by a test |
| CampArtLayout chest | - | Chest right edge about 4.25 u, past the 4 u reach (IN-04) | Info | Must-have only requires the centre inside the reach |
| game/inspection previews | - | Hub previews still show the old proportions (IN-05) | Info | Hub excluded from scope by the plan and by the keep-inspection-hub rule; follow-up noted in SUMMARY |

### Human Verification Required

### 1. Deer arrow box height (1.5 u instead of the planned 1.6 u)

**Test:** Review `CampWildlifeResources.DeerHeightSubunits = 1500` and spec 17.3 "Animal arrow boxes".
**Expected:** Accept 1.5 u. Reason from review CR-01: a 1.6 u box equals the 1.6 u character release height, and with inclusive box edges every level friendly shot would hit a deer. 1.5 u still matches the drawn deer (eat pose about 1.56 u).
**Why human:** This is an intentional change to the literal must-have. Only the creator can accept it.

To accept it, add to this file's frontmatter:

```yaml
overrides:
  - must_have: "An animal's arrow box follows its drawn size: a rabbit 0.4 u wide and 0.4 u tall, a deer 2 u wide and 1.6 u tall; hunters still aim at the box centre and hit"
    reason: "Deer box is 1.5 u tall instead of 1.6 u (review CR-01): a box as tall as the 1.6 u release height made every level friendly shot hit a deer. 1.5 u still follows the drawn deer (eat pose about 1.56 u). Recorded in spec 17.3."
    accepted_by: "{creator}"
    accepted_at: "{ISO timestamp}"
```

### 2. Creator acceptance of the proportions

**Test:** Look at the recorded captures in `.local/runs/game-tests/229b35f7-d68d-4bb3-83bc-eeca13c52b66/`: draw-main-tier3-14, draw-main-status-13, draw-window-stash-1, draw-sites-completed-9, draw-repairs-tower-12, draw-night-carcass-16 and draw-world-walked-1.
**Expected:** The hall door is a little taller than the survivor, the chest is knee to hip high, archers are about as tall as the survivor and stand on platforms, and the bush, rabbit and deer carcass are at real size. Nothing floats. The creator accepts the proportions or names a factor to change.
**Why human:** This is a visual judgment, and the plan's own "Human check" requires the creator to accept it.

### 3. Tier 3 hall and platforms without the camp panel

**Test:** In the game, look at a tier 3 main building with no camp window open.
**Expected:** Both tower-1 platforms at ±11 u are clearly visible under the archers. Where a platform overlaps the berry bushes and the right fruit-tree crown (WR-04), it still reads acceptably.
**Why human:** The only tier 3 captures show the scene dimmed behind the camp panel. No capture shows a stump or a living deer either; those are covered only by the pure tests and the headless cases.

### Gaps Summary

No blocking gap. The code delivers every presentation must-have. The scale table, the main-building composition, the platforms, the plant and wildlife factors and the Core animal boxes all exist, are wired into the draw paths and Core, and are proven by passing pure tests. The protected files are unchanged, and the hash cascade is consistent. One must-have number differs from the plan: the deer box is 1.5 u tall instead of 1.6 u. This was an intentional fix from the review and is recorded in spec 17.3. It needs the creator's acceptance, through the override above, rather than a code change. The creator also still has to accept the proportions visually, as the plan requires.

---

_Verified: 2026-12-21T18:55:00Z_
_Verifier: Claude (gsd-verifier)_
