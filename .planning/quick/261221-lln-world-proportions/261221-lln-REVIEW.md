---
phase: quick-261221-lln-world-proportions
reviewed: 2026-12-21T00:00:00Z
depth: standard
files_reviewed: 24
files_reviewed_list:
  - specs/0.1/initial-spec.md
  - src/godot-game/core/camp/resources/CampWildlifeResources.cs
  - src/godot-game/game/content/pack-index.json
  - src/godot-game/game/content/packs/compatibility.json
  - src/godot-game/game/content/packs/delivery.json
  - src/godot-game/game/content/packs/text-data.json
  - src/godot-game/game/content/schema/fields-foundation.json
  - src/godot-game/game/content/schema/fields-items-combat.json
  - src/godot-game/game/foundation/FoundationWorld.tscn
  - src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs
  - src/godot-game/game/foundation/camp/cues/CampArtLayer.cs
  - src/godot-game/game/foundation/camp/cues/CampArtLayout.cs
  - src/godot-game/game/foundation/camp/cues/CampArtModel.cs
  - src/godot-game/game/foundation/camp/cues/CampArtReader.cs
  - src/godot-game/game/foundation/camp/cues/CampArtScale.cs
  - src/godot-game/game/foundation/camp/cues/CampArtSprite.cs
  - src/godot-game/game/foundation/camp/cues/CampGuardPost.cs
  - src/godot-game/game/foundation/camp/cues/CampWorldGroups.cs
  - src/godot-game/game/foundation/camp/cues/CampWorldScene.cs
  - src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs
  - src/godot-game/tests/verification/KingdomZombies.Phase1.Tests.csproj
  - src/godot-game/tests/verification/Phase07WildlifeTests.cs
  - src/godot-game/tests/verification/Phase07WorldCueTests.cs
  - src/godot-game/tests/verification/WorldProportionTests.cs
findings:
  critical: 1
  warning: 4
  info: 5
  total: 10
  necessity: 0
status: clean
rereview:
  range: 5d0e6685..d966afb2
  files_reviewed_list:
    - specs/0.1/initial-spec.md
    - src/godot-game/core/camp/definitions/CampWorldReader.cs
    - src/godot-game/core/camp/guards/GuardGeometry.cs
    - src/godot-game/core/camp/resources/CampWildlifeResources.cs
    - src/godot-game/game/content/pack-index.json
    - src/godot-game/game/content/packs/compatibility.json
    - src/godot-game/game/content/packs/delivery.json
    - src/godot-game/game/content/packs/text-data.json
    - src/godot-game/game/content/schema/fields-foundation.json
    - src/godot-game/game/content/schema/fields-items-combat.json
    - src/godot-game/game/foundation/camp/cues/CampArtLayout.cs
    - src/godot-game/game/foundation/camp/cues/CampArtScale.cs
    - src/godot-game/tests/verification/Phase07AttachmentTests.cs
    - src/godot-game/tests/verification/Phase07CampDefinitionsTests.cs
    - src/godot-game/tests/verification/Phase07GuardTests.cs
    - src/godot-game/tests/verification/Phase07HuntTests.cs
    - src/godot-game/tests/verification/Phase07WildlifeTests.cs
    - src/godot-game/tests/verification/WorldProportionTests.cs
  findings:
    critical: 0
    warning: 0
    info: 3
    total: 3
  open_accepted: [WR-04, IN-02, IN-04, IN-05]
---

# Quick 261221-lln: Code Review Report

**Reviewed:** 2026-12-21
**Depth:** standard
**Files Reviewed:** 24 (the 6 repinned JSON files were checked for hash consistency only)
**Status:** clean (after the re-review of fixes; see the last section)

## Summary

I reviewed `git diff dev...HEAD` on `feature/261221-lln-world-proportions` against the PLAN, the CONTEXT, docs/workflow/code-review.md and the code index. I traced the changed code into its callers and inputs: `RunProjectiles.Trace`/`Sweep`, `RunWorldGeometry.FirstContact`/`Clip`, `HuntDuty.Shoot`, `GuardGeometry.MainMounts`/`Place`, `RunCampResources` snapshot validation, `CampWorldReader.ReadPrey`, and the packaged `main-buildings.json`, `towers.json`, `guards.json` and `map-sites.json`.

What checks out:
- **Hash cascade is consistent.** The new spec sha256 (`dc53b6e0…`) matches both schema `sourceSha256` values. The recomputed sha256 of both schemas, `text-data.json`, `delivery.json` and `compatibility.json` matches every pin in `text-data.json`, `delivery.json`, `compatibility.json` and `pack-index.json`. Byte sizes are unchanged, because only 64-hex values were swapped. None of the old hashes, including the old `pack-index.json` sha, appear anywhere in the worktree.
- **No scale is applied twice or skipped** in `ProjectSite`, `DrawNodes`, `DrawCommon`, `DrawTree` or `ProjectGuard`. Each layer's position is in world px, and the sprite `Scale` is that layer's world px per art px. Registration offsets are scaled by the same factor as the sprite, so feet and bases stay on the ground line. Factor 1 reproduces the old drawing exactly.
- **Composed hall props stand on the canvas bottom.** In the baked hall, the crates (`y 68 + 20`), the fire and the chest already sat on the canvas bottom, and only the facade floated 10 art px above it. Dropping that set-back is therefore correct.
- **Main-building rubble is grounded.** The defeated rubble's alpha box ends at the canvas bottom (y 88), so the single-layer rubble also stands on the ground.
- **The platform draws under the archer.** The platform group is created after the guard group, and its sprites use `ZIndex -1`, so the platform draws under its archer.

Main concerns:
1. The new deer arrow box is exactly as tall as the character release height. Because the box test includes its edges, every level friendly shot now hits a deer. This is a gameplay change that neither the specification nor any test records.
2. Shrinking the camp archers moved the drawn bow away from the point where Core starts their arrows.
3. `BoxSize` fails during the host step instead of when content loads, and its comment makes a validation claim that is not true.
4. The new main-building platforms are drawn over the berry bushes at ±10 u.

The inspection hub was left out of scope on purpose (see IN-05). No build or test was run for this review; it reads code only.

## Fix Status

Fixed on 2026-12-21 by gsd-code-fixer on `feature/261221-lln-world-proportions` (pushed, head `d966afb2`). Checks were run in the worktree checkout: `basic.strict-build` PASS 1/1; `phase07.headless.hunting`, `phase07.headless.guards` and `phase07.headless.main-tiers` PASS 3/3; `asset-bindings.cjs --check` PASS valid=180; the four cascade cases (`asset-pipeline.data.foundation`, `asset-pipeline.data.items-combat`, `asset-pipeline.text.catalog` and `asset-pipeline.text.compatibility`) PASS 4/4. The pure test classes all passed: WorldProportionTests 16, Phase07WildlifeTests 19, Phase07WorldCueTests 23, Phase07GuardTests 18, Phase07ReviewTests 13, Phase07AttachmentTests 8, Phase07HuntTests 11 and Phase07CampDefinitionsTests 15. Every Phase06* and Phase07* class also passed after the Core guard change.

| Finding | Status | Commit(s) |
| --- | --- | --- |
| CR-01 | Fixed. The deer box is now 1.5 u, below the 1.6 u release height. A new fact shows that a level shot flies over a deer and that a shot descending to 1 u beyond the deer strikes it. The AnimalAim comment is corrected, and 17.3 records both behaviours. Phase07HuntTests had been failing on the branch since 6f69e9f4 (old box sizes: aim 500 and touching neighbours), so it was moved to the new boxes. | bb3db47d, 1564f95f, 58ed8e04 |
| WR-01 | Fixed (Core change). GuardGeometry.DrawnArcherScale = 0.75 scales the DT-11 projectile origin. Every tower and main archer now releases 1.03 u above its feet and 1.125 u ahead, from the drawn bow. Spec 17.3 records this, and its "changes no other gameplay rule" sentence now names it. No content change was needed. | 19b47318, 58ed8e04 |
| WR-02 | Fixed. CampWorldReader.ReadPrey rejects any prey other than rabbit or deer at load (`preyId.<id>`). The comment in CampWildlifeResources.BoxSize is corrected, and a rejection case was added to Phase07CampDefinitionsTests. | 5379c4a1 |
| WR-03 | Fixed. `Archers_DrawnBowIsCoreRelease` builds the Core mounts: the tier 3 main mounts and every tower tier 1–3 socket. For each one, it checks that the drawn guards.json shoulder plus the release offset at the archer factor is within 1 world px of `GuardGeometry.Release`. | 19b47318 |
| WR-04 | Not fixed: no clean presentation-only fix. The archer posts at ±11 u are already inside the drawn berry bush (base about ±8.8 to ±11.2 u). Only about 0.3 u separates the bush from the fruit-tree crown (starting at about ±11.5 u). Any platform tall enough for the 5.25 u socket therefore overlaps one or both. The platform stays at z −1, behind the bushes and characters. To be checked in the capture review (F3). | — |
| IN-01 | Fixed. Destroyed tier 1 now draws its `boxes-rubble` part at the prop scale, centred where the intact crates stood and resting on the ground. Its TopPixels is 11. Spec 17.3 wording now matches: tier 2/3 rubble at half size, tier 1 crate rubble at the prop size. | c1246a4a, 58ed8e04 |
| IN-02 | Not changed. Sibling order would draw the platform over the berry bushes and characters, because the platform groups are created after the plant and actor groups. That would be worse than the 1 px GroundLine overlap. Keeping z −1 is deliberate. | — |
| IN-03 | Fixed. The fact is renamed to `AnimalBox_ShotAtBoxCentre_Hits`, and its summary points to Phase07HuntTests and `phase07.headless.hunting` for HuntDuty. | 3b91e18a |
| IN-04 | No change (by decision). | — |
| IN-05 | No change (known gap; the inspection hub is untouched). | — |

The spec hash cascade followed the e7d373ca/5d0e6685 precedent. The spec and the repinned schemas, text-data, delivery and compatibility are in 58ed8e04 (a second repin pass changed nothing, and `text-data.cjs --author-documentation` made no change). pack-index.json was regenerated on a clean tree in d966afb2.

## Critical Issues

### CR-01: Deer arrow box top equals the release height, so level friendly shots now hit deer (undocumented gameplay change)

**File:** `src/godot-game/core/camp/resources/CampWildlifeResources.cs:29`, `specs/0.1/initial-spec.md:1052-1058`, `src/godot-game/tests/verification/Phase07WildlifeTests.cs:798-801`
**Issue:**
- `DeerHeightSubunits = 1600` is exactly `RunProjectiles.ReleaseHeightSubunits = 1600` (`core/combat/RunProjectiles.cs:22`).
- `RunWorldGeometry.Clip` (`core/world/RunWorldGeometry.cs:45-62`) includes the box edges: for a level path at `y == top`, `Min(start,end) > maximum` is false and `first <= last` holds.
- So any level shot from a survivor (`HitsWildlife`: `!Hostile && SourceKind == Survivor`, `RunProjectiles.cs:129-132`) that crosses a deer's 2 u-wide box now becomes a `ProjectileKind.Wildlife` contact. The arrow is spent and the deer takes damage.
- Shots that descend toward a zombie are also affected. An NPC aims 1 u above the target's feet (17.2), so its arrow falls from 1.6 u to 1.0 u and passes through a 1.6 u deer box anywhere along the path. With the old 1 u box, only a deer right next to the target was at risk.
- Spec 17.2 promised that "A level shot at shoulder height therefore hits a standing target" and was written against a 1 u animal box. 17.3 says "It changes no other gameplay rule".

Observable consequences:
- Players and defending NPCs lose arrows to deer while fighting zombies through the wildlife zones.
- They kill deer by accident, and those deer become carcasses outside any hunting order.

No test covers this. The `AnimalAim` comment in `Phase07WildlifeTests.cs:798-801` still says "so a level shot would fly over the animal", which is now false for deer.

**Fix:** Pick one and record it:
- Keep level shots passing over deer, as 17.2 intended. Make the deer box strictly lower than the release height, or make the top edge exclusive for wildlife. For example:
  ```csharp
  /// <summary>The height of a deer's arrow box: 1.5 u, below the 1.6 u character release height (17.3).</summary>
  internal const long DeerHeightSubunits = 1500;
  ```
  Then add a fact: a level survivor shot across a deer's box does not hit it, and an NPC shot at a zombie behind a deer behaves as decided.
- Or, if the creator accepts that deer now block shoulder-height shots, state it in 17.3. Something like: "a deer's box now reaches the shoulder release height, so a level friendly shot that crosses a deer hits it". Add a test that pins this, and fix the `AnimalAim` comment.

## Warnings

### WR-01: Shrinking the camp archers moved the drawn bow away from Core's arrow release point

**File:** `src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs:367-375`, `src/godot-game/game/foundation/camp/cues/CampArtScale.cs:21`
**Issue:**
- Guards are now drawn at 1.5 world px per art px (`Archer = 0.75`).
- Core still starts their arrows from `projectileOrigin [12, -11]` art px at the authored 2 px per art px (`GuardGeometry.Place`, `core/camp/guards/GuardGeometry.cs:139-141`, `config/towers.json`). That is 1.375 u above the socket and 1.5 u ahead of it, which matches `guards.json` `shoulder [11,10]` and `releaseOffset [12,0]` at the old scale.
- The drawn shoulder is now 11 × 1.5 / 16 = 1.03 u above the feet, and the bow is 1.125 u ahead.
- Every camp archer's arrow therefore appears about 0.34 u (5.5 world px) above and 0.375 u (6 px) ahead of the drawn bow.
- Tower archers matched Core exactly before this change, so for them this is a regression. Quick 261220-r7k ("arrows from bow height") had just fixed the same kind of mismatch for characters.

**Fix:** Pick one:
- Scale Core's guard release by the archer factor: use `projectileOrigin × 0.75`, or author a separate release offset. This is a combat-geometry change, so record it in 17.3.
- Or keep the archers at full size.

Either way, add a pure fact that compares the drawn shoulder and bow position of `art.Guard(0)` at `CampArtScale.Archer`, placed at `post.Height`, with `GuardGeometry.Release(...)` for the same mount.

### WR-02: `BoxSize` fails during the host step instead of at content load, and its validation claim is untrue

**File:** `src/godot-game/core/camp/resources/CampWildlifeResources.cs:82-94`
**Issue:**
- The comment says "Content validation admits only the rabbit and deer prey". However, `CampWorldReader.ReadPrey` (`core/camp/definitions/CampWorldReader.cs:148-162`) accepts any `preyId`, and `ReadBatch` only checks that each batch entry is in that dictionary.
- Snapshot restore (`RunCampResources.cs:125-129`) checks species against the same open prey dictionary.
- So a content pack with a third prey is accepted at load. `BoxSize` then throws `InvalidOperationException("WILDLIFE_SPECIES …")` inside `RunProjectiles.Trace` and `HuntDuty.Shoot` on the first friendly arrow or hunt in every host step, instead of failing once at definition load.
- The presentation side quietly returns factor 1 for unknown species (`CampArtScale.Species`), so the two layers also disagree.
- Today's pinned content holds only rabbit and deer, so the throw cannot fire yet. The comment, though, states a guarantee the code does not enforce.

**Fix:** Enforce the closed set where content loads. For example, in `ReadPrey`:
```csharp
Require(condition: id is "rabbit" or "deer", field: "prey." + id);
```
Then correct the comment to point at that check. Alternatively, put the box size on the prey row in content so new species bring their own size.

### WR-03: The archer and platform test claims Core parity but only asserts hand-written constants

**File:** `src/godot-game/tests/verification/WorldProportionTests.cs:228-264`
**Issue:**
- The summary says the main-building archers stand "at its first socket height (84 world px, Core's release basis)". The PLAN's must-have also says "at the tower-1 socket height that Core releases its arrows from".
- The test only checks `post.Height == (48 - 6) * 2` and the platform key. It never compares with `GuardGeometry.MainMounts`/`Release`.
- Core measures from the DT-10 collision-rect anchor and adds `projectileOrigin`. The presentation measures from the art anchor and ignores `projectileOrigin`.
- So the test cannot detect a divergence like WR-01, or a future change to the collision rect or socket data. It proves agreement with a constant, not with Core.

**Fix:** Derive the expectation from Core in the same test. Build the packaged session, read the main mount's `ReleaseY` (`GuardGeometry` mounts for a completed tier 3 main), and assert that the drawn feet height plus the scaled shoulder and bow offset lands within a pixel of it. Alternatively, reword the summary and drop the "Core's release basis" claim.

### WR-04: The new main-building platforms are drawn over the berry bushes and the edge of the fruit trees

**File:** `src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs:379-393`, `src/godot-game/game/foundation/camp/cues/CampArtCatalog.cs:313-330`
**Issue:**
- Each tier 3 main archer now gets a full `tower-1` drawing (44 art px × 2 = 5.5 u wide), centred on its post at ±11 u, so it spans about ±8.25 to ±13.75 u.
- `config/map-sites.json` puts `left.berry.1` / `right.berry.1` at ±10 u, with `interactionRadius 3`. It puts `left.fruit.1` / `right.fruit.1` at ±16 u; that fruit art is about 9 u wide, so it starts near ±11.5 u.
- The platform (z −1) is therefore drawn behind the berry bush the player and the gatherers work at, and it overlaps the fruit tree's crown.
- It has no collision. Characters gathering berries stand inside the drawn tower.
- None of the planned rendered cases names this overlap. `phase07.solo.main` is the only one that shows tier 3 archers.

**Fix:** Get a creator decision recorded in the SUMMARY. Options:
- Draw a narrower platform (for example only the tower's deck/top part, or the tower at a smaller factor).
- Move the drawn platform to the Core post plus `bodyX` with a smaller footprint.
- Accept the overlap explicitly.

Add the overlap to the capture-review checklist (F3) so the rendered run looks at it.

## Info

### IN-01: Tier 1 rubble and the tier 1 intact layout use different horizontal scales

**File:** `src/godot-game/game/foundation/camp/cues/CampArtLayout.cs:519-528`, `src/godot-game/game/foundation/camp/cues/CampArtScale.cs:723-724`
**Issue:**
- Composed tier 1 props are placed at canvas positions scaled by `Hall` (1.0 world px per art px), so the crates sit at about −72 px and the chest centre at +61.5 px.
- `tier-1-defeated` is one baked layer scaled about its anchor by `Prop` (0.7), so its debris spreads only about ±56 px.
- When tier 1 is destroyed, the rubble therefore jumps inward compared with the props it replaces.
- 17.3 also says "the main building's construction frames and its rubble are drawn at half their former size", but tier 1 rubble is drawn at 0.35.

**Fix:** Scale `tier-1-defeated` positions consistently, or reword 17.3 so it says tier 1 rubble is drawn at the prop scale.

### IN-02: Platform sprites at z −1 draw under the scene's `GroundLine`

**File:** `src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs:388`
**Issue:** `GroundLine` (`FoundationWorld.tscn`, width 2, z 0, earlier in the tree) now draws over the bottom pixel row of the platform. Every other camp sprite draws over that line. The effect is cosmetic: about 1 px.
**Fix:** Keep the archer above the platform with sibling order instead of a negative z. For example, create or move the platform group before the guard group (`MoveChild`), or give the guard sprites `ZIndex = 1`.

### IN-03: The "hunter" test exercises the player attack path, not `HuntDuty`

**File:** `src/godot-game/tests/verification/WorldProportionTests.cs:379-393`
**Issue:** `AnimalBox_HunterShotStillHits` fires through `session.Attack` with the test helper `AnimalAim`. `HuntDuty.Shoot` (`core/camp/duty/HuntDuty.cs:116-120`) is covered only by the headless `phase07.headless.hunting` case, so the pure test name overstates what it proves.
**Fix:** Rename it to something like `AnimalBox_ShotAtBoxCentre_Hits`, or drive an NPC hunting order in the pure test.

### IN-04: The chest's centre is inside the 4 u reach but its right half is not

**File:** `src/godot-game/tests/verification/WorldProportionTests.cs:114-127`
**Issue:** The chest is drawn from 53.45 to 69.55 world px, which is 3.34 to 4.35 u. A player standing visually at the chest's right side, beyond 4 u, cannot open the stash. The test and 17.3 only claim that the centre is inside the reach.
**Fix:** Optional. Record this as a known limit, or nudge the chest's composed x so its right edge is at or inside 4 u.

### IN-05: The inspection hub previews still show the old proportions

**File:** `src/godot-game/game/inspection/BuildingPreview.cs`, `src/godot-game/game/inspection/WorldPreview.cs`, `src/godot-game/game/inspection/ScaleComparison.tscn`
**Issue:** The PLAN excludes the hub on purpose, so these files are not part of the diff. The developer hub, which is kept after release, now shows a different main-building, chest, archer and wildlife scale from the game.
**Fix:** List this as a known gap in the SUMMARY, and file a follow-up to drive the hub previews from `CampArtScale`/`CampArtLayout`.

## Re-review of fixes (5d0e6685..HEAD)

**Re-reviewed:** 2026-12-21, standard depth, read-only, on `feature/261221-lln-world-proportions` at `d966afb2`. Commits: bb3db47d, 1564f95f, 5379c4a1, 19b47318, c1246a4a, 3b91e18a, 58ed8e04, d966afb2.
**Verdict:** clean. No BLOCKER or WARNING is left open. WR-04 stays open by the orchestrator's decision and goes to the capture review (F3); IN-02, IN-04 and IN-05 were left alone the same way. There are three new Info notes below, and none of them blocks.

### Per-finding verification

| Finding | Re-review result |
| --- | --- |
| CR-01 | **Resolved.** `DeerHeightSubunits = 1500` (`CampWildlifeResources.cs:32`) is now below `ReleaseHeightSubunits = 1600`. Because `Clip` includes the box edges, a level path at y 1600 now misses a 1500 box, and the rabbit box (400) was already lower. `AnimalBox_LevelShotFliesOverADeer` can tell the two cases apart: its level case would hit a 1600 box. Its descending case shows the path really crosses the deer within 600 ms. The shooter stands right of the deer at −11 u and aims at −14 u, the same geometry `AnimalBox_ShotAtBoxCentre_Hits` uses. The hunter aim moved to 750 (`Phase07HuntTests.cs:230`), the middle of the 1.5 u box. The new neighbour positions touch exactly: the rabbit box spans 39 800–40 200 and the deer box 40 200–42 200. No stale `1600`/`1.6 u tall` deer reference is left in the code, tests or docs. |
| WR-01 | **Resolved.** `GuardGeometry.Place` (`GuardGeometry.cs:145-150`) multiplies `projectileOrigin` by `DrawnArcherScale = 0.75m`. Tower 1 gives 5250 + 1031.25 = 6281.25, tower 2 6406.25 and tower 3 7906.25, with a reach of 9 × 125 = 1125. Every repinned expectation in Phase07GuardTests and Phase07AttachmentTests matches this arithmetic, including the left/right attachment cases (MainX ∓ 11 000 ± 1125 = ∓9875 and ∓12 125). No regression was found in the rest of the chain. `ReleaseY`/`ReleaseReach` are used only by `GuardGeometry.Release` and so by `RunCampGuards.Fire`. Target selection, range, damage and interval never read them. Friendly structure arrows trace only terrain blockers and hostile survivors, never defenses (`RunProjectiles.cs:232-253`), so the lower and closer start cannot hit the archer's own tower. Arrow positions are `decimal` all the way through snapshot capture and restore (`SnapshotCombatRecords.cs:72-79`). The 0.25-subunit value is exact and computed the same way on every peer. The repinned spec cascade changes `compatibility.json`, so peers on mismatched builds are still told apart. The presentation's release trigger window (`CampArtCatalog.ReleaseSubunits = 2000`) still covers the 1125 reach. |
| WR-02 | **Resolved.** `ReadPrey` now requires `id is "rabbit" or "deer"` (`CampWorldReader.cs:154`), before any other field is read. Snapshot restore checks species against that same prey dictionary, so a third species is now rejected when content loads or a snapshot is restored, and never mid-step. The `BoxSize` comment (`CampWildlifeResources.cs:85-89`) now describes what the code does. The `preyId.wolf` rejection case uses the existing `RejectChange` pattern. |
| WR-03 | **Resolved.** `Archers_DrawnBowIsCoreRelease` builds the Core mounts through a real session for the tier 3 main and for towers 1–3, and compares `GuardGeometry.Release` with the drawn guards.json shoulder plus `releaseOffset` at the archer factor, within 1 world px. Before the fix the gap was about 5.5 px vertically and 6 px horizontally, so the test would have caught WR-01. A drift of 0.05 in either 0.75 factor also exceeds the 1 px tolerance. The test reads `guards.json` through `ProofProtocol.Root`. That is a tracked file, so it is an allowed input on a fresh clone. |
| IN-01 | **Resolved.** For tier 1 only (`crates is null`), `AddMain` now composes `defeated` as `boxes-rubble`, placed with the same `Placed` math as the intact crates (`CampArtLayout.cs:57-63`). `boxes-rubble` is 28×16 and so is as wide as `boxes`, so the two have the same centre. `CampArtScale.MainPart` sends the `boxes` prefix to `Prop`, and TopPixels is 16 × 0.7 → 11. Tier 2 and 3 rubble still draws as one baked layer at `Hall`. Composition keys are the baked part keys and are unique per tier. Only the old baked `tier-1-defeated` held an extra small wood fragment (atlas x ≈ 393). It is no longer drawn, which is a negligible cosmetic loss. |
| IN-03 | **Resolved** (rename and summary only). |

### Hash repins (58ed8e04, d966afb2)

I recomputed the hashes over the committed bytes (the worktree is clean apart from this file):
- spec `f63c8ed5…5d11`: equals `sourceSha256` in both `fields-foundation.json` and `fields-items-combat.json`.
- `fields-foundation.json` `9fba7379…0598`, `fields-items-combat.json` `3339387a…4db8`: these equal their pins in `text-data.json` and `pack-index.json`.
- `text-data.json` `dd09c53e…912e`: equals its pins in `delivery.json`, `compatibility.json` and `pack-index.json`.
- `delivery.json` `8a0f4368…f4d9`, `compatibility.json` `c5746453…97cf`: these equal their `pack-index.json` pins.

The byte counts in `pack-index.json` (1123, 83907, 229491, 146896, 640704) equal the file sizes. None of the old hashes appears anywhere in the worktree: spec `dc53b6e0…`, `634306…`, `afc616…`, `6824e7…`, `0c60a0…`, `e6f2f8…`, and the old and new `pack-index.json` hashes. The pack index is not pinned elsewhere, as in the 5d0e6685 precedent.

### Spec 17.3 against the code

- The intro sentence now lists the three changes (drawn size, animal arrow box, camp archer release point), and they match the diff. The `ReadPrey` closed set is content validation, not a gameplay rule, so "no other gameplay rule" still holds.
- **Main building:** tier 2 and 3 rubble at half size and the tier 1 crate rubble at the prop size "where the crates stood" match `AddMain` and `CampArtScale`.
- **Camp archers:** "0.75 of their former size, about 2 u tall" matches the code (21 × 1.5 / 16 = 1.97 u). The release point "1.03 u above the archer's feet and 1.125 u ahead … instead of 1.375 u and 1.5 u" matches `Place` (1.03125 u and 1.125 u). The archer's feet are the socket height, and "ahead" is measured from `PostX + BodyX`. The quoted 17.2 phrase "release from their own mounts … as before" is accurate.
- **Animal boxes:** "2 u wide and 1.5 u tall", "both boxes stay below the 1.6 u character release height" and the descending NPC-shot sentence match `BoxSize`, `Clip` and the new fact.

### New findings

#### IN-06: The descending-shot case does not check that the hit is the deer

**File:** `src/godot-game/tests/verification/WorldProportionTests.cs:450-452`
**Issue:** `AnimalBox_LevelShotFliesOverADeer` asserts `Impacts.Any(kind == Wildlife)`. Its summary claims the descending shot "strikes it", meaning the deer. The current geometry makes the deer the only possible first contact: the shooter is right of −11 u and the arrow stays above 1.0 u until −14 u. Still, the assertion would also pass if another animal were hit, whereas its sibling `AnimalBox_ShotAtBoxCentre_Hits` pins `(Kind, TargetId)`.
**Fix:** In the `hits` case, assert `Impacts.ShouldHaveSingleItem()` has `(ProjectileKind.Wildlife, DeerId)`. Keep `Any(...) == false` for the level case.

#### IN-07: Core's `DrawnArcherScale` and the presentation's `CampArtScale.Archer` must be kept equal by hand

**File:** `src/godot-game/core/camp/guards/GuardGeometry.cs:34`, `src/godot-game/game/foundation/camp/cues/CampArtScale.cs:24`
**Issue:** The gameplay release offset now depends on a presentation drawing factor. That factor exists as two separate literals, `0.75m` in Core and `0.75` in the presentation, and only `Archers_DrawnBowIsCoreRelease` keeps them equal. This is not a defect today, and the comments point at each other.
**Fix:** Optional. Author the factor once in content, for example a guard draw scale in `towers.json`/`guards.json` read by both layers. Otherwise keep the test as the guard and leave it as is.

#### IN-08 (existed before this task, not a regression): Core picks the release side from the structure post, but the drawing faces from the archer's own x

**File:** `src/godot-game/core/camp/guards/GuardGeometry.cs:79`, `src/godot-game/game/foundation/camp/cues/FoundationCampWorld.cs:364-365`
**Issue:** `Release` picks its direction from `sign(targetX − mount.PostX)`, the tower centre. `ProjectGuard` faces the archer from `post.X`, which is `PostX + BodyX`. Take a tier 2 or 3 side archer (BodyX ±1.75 u or ±3.75 u) whose target stands between the tower centre and that archer, as a zombie striking the tower can. Core releases 1.125 u on the far side while the archer is drawn facing the other way, so the arrow appears about 2.25 u from the drawn bow. `Archers_DrawnBowIsCoreRelease` checks only the `post.Facing` side with a far target, so it does not cover this case. Neither side's code changed in these fixes.
**Fix:** File a follow-up. Either take the direction from `mount.PostX + mount.BodyX` in Core (a small gameplay change, record it in 17.3), or face the drawn archer from the structure post.

### Verification limits

This re-review read code only: no build or test was run by the reviewer, and I relied on the fixer's recorded PASS results for strict-build, the headless cases and the pure classes. I recomputed the hashes locally with `sha256sum`. No rendered or LAN case was run. The visual results of the fixes (the tier 1 rubble, the archer bow alignment, the WR-04 overlap) still need the capture review (F3).

---

_Reviewed: 2026-12-21_
_Reviewer: Claude (gsd-code-reviewer)_
_Depth: standard_

## Review of the capture-review fix (f586a499)

The final capture review (F3) found that the tier 3 main archers' watch platforms were invisible. Their sprites used
z -1, which put them behind the opaque `Sky` ColorRect on the same canvas (`Foundation.tscn`). IN-02 had only
considered `GroundLine`. Fix f586a499 draws the platform group at z 0 and moves it to the camp root's first child, so it
sits behind every other camp sprite (bushes, characters, the archers) and in front of the sky.

- Scope: `FoundationCampWorld.ProjectGuard` body and its summary only; no new member, no Core, content or test change.
- Nothing in the presenter or `CampWorldGroups` depends on child order (`Prune` and `Place` look groups up by name).
- The platform is redrawn only when its key changes. Moving it to index 0 on every redraw is idempotent.
- `basic.strict-build` passes.
- Verdict: **clean**. WR-04 (platform over the bushes) is now visible and is judged in the rerun capture review.
