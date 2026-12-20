---
phase: quick-261220-r7k
plan: 01
subsystem: character-presentation
tags: [inspection-hub, rig, combat, arrows, engine-exit]
status: complete
requires: [quick-261219-m5e]
provides:
  - "Selection outline for a rig humanoid in the inspection hub"
  - "Rig page hides the nocked arrow while the hand holds no bow"
  - "Blocking collection when the game root leaves the tree"
  - "Arrows leave from bow height; body-height arrow hit box; specification amendment 17.2"
affects:
  - src/godot-game/game/inspection
  - src/godot-game/game/foundation
  - src/godot-game/core/combat
  - src/godot-game/core/camp
  - src/godot-game/game/content
  - specs/0.1/initial-spec.md
  - docs/workflow/engine-defects.md
key-files:
  created:
    - src/godot-game/game/inspection/rig/RigSilhouette.cs
  modified:
    - src/godot-game/game/inspection/CorpsePreview.cs
    - src/godot-game/game/inspection/rig/RigPanel.cs
    - src/godot-game/game/foundation/FoundationRoot.cs
    - src/godot-game/core/combat/RunProjectiles.cs
    - src/godot-game/core/combat/RunTrajectoryContact.cs
    - src/godot-game/core/camp/CampActionPhase.cs
    - src/godot-game/game/foundation/rig/RigBow.cs
    - specs/0.1/initial-spec.md
decisions:
  - "A character's arrow starts 1.6 u above its feet, one value for every body; towers keep their mounts"
  - "The arrow hit box of a survivor or zombie is 2 u tall (was 1 u)"
  - "A defending camp member aims at the middle of the target body"
  - "The rig page hides the nocked arrow and locks its selector; the selector keeps its choice"
metrics:
  completed: 2026-12-20
plan_head_before: 76e455af
plan_head_after: 1ca96fda
---

# Quick Task 261220-r7k: four follow-ups to the skeletal character rig Summary

Four gaps that quick task [261219-m5e](../261219-m5e-skeletal-character-rig/261219-m5e-SUMMARY.md) recorded are closed in one pull request. The steps and decisions are in the [plan](261220-r7k-PLAN.md).

## What changed

| Fix | Result |
| --- | --- |
| Rig outline | A selected rig humanoid in the hub (corpse page and group scene) gets the selection outline. `RigSilhouette` repeats the engine's bone blend for the rig polygons and marks the outline mask where the sheet is not transparent |
| Nocked arrow | The rig page leaves the nocked arrow out while its hand holds no bow and locks that selector. The selector keeps its choice, so the arrow returns with the bow |
| Exit collection | `FoundationRoot._ExitTree` ends with a blocking collection, the same step that removed the hub exit texture leak. `docs/workflow/engine-defects.md` records it |
| Arrow height | A character's arrow starts 1.6 u above its feet. The arrow hit box of a survivor or zombie is 2 u tall. A defending camp member aims at the middle of the target body. The drawn bow points along the flight line. Specification amendment 17.2 |

## Behaviour changes that follow from the arrow rule

- A level shot flies at shoulder height. An animal's arrow box stays 1 u tall, so a level shot passes over an animal; the player aims at the animal.
- Nobody can jump over a level arrow (a jump is 1.5 u). A shot aimed at the ground under a jumper can still pass under the feet.
- A defending archer whose target stands at the same x now shoots down and hits; before, the shot was refused as zero-length.
- Tower and main-building arrows are unchanged, but they meet the taller box slightly earlier.
- In the fixture field a level shot to the right from the start position now stops at the raised terrain blocker (its lower edge is at 1.2 u).
- No game code makes zombies shoot yet. When that is written it should use the body-centre aim.

## Review

A separate read-only review covered the three hub and exit commits. It found no blocker. Fixed from it: the outline now cuts each face at rest as the engine does, skips faces with a bad vertex number, leaves out internal vertices and reads a copy of the sheet image; the corpse case requires the outline of a lying corpse to be flat, which depends on the bone blend. The agent also looked at enlarged outline images of standing, collapsing and lying figures.

Not covered by a test: the transparency test of the outline (a blockier outline would still pass), and the nocked arrow of the right hand (the code path is the same as the left).

The specification amendment changed the bytes of `specs/0.1/initial-spec.md`, so the recorded hashes that depend on it were refreshed (two schema files, the text data, delivery and compatibility packs, the pack index).

## Checks

All commands run from the repository root with `KZ_GODOT` set to the pinned Godot 4.7.2 console executable. The code head is `1ca96fda`; later commits change documents only.

| Check | Command | Revision | Exit | Result |
| --- | --- | --- | --- | --- |
| Pull-request set | `node src/godot-game/tools/game-tests/check.cjs --pr` | `1ca96fda` | 0 | PASS 4/4 |
| Tier 1 | `... check.cjs --tier 1` | `1ca96fda` | 0 | PASS 1/1 |
| Tier 2 (headless game, LAN, asset pipeline, packaged game) | `... check.cjs --tier 2` | `1ca96fda` | 0 | PASS 83/83 |
| Tier 3 (rendered) | `... check.cjs --tier 3 --review FILE` | `1ca96fda` | 1 | NEEDS_REVIEW: 64/64 objective checks passed; the hub image judgments are left to a person by design |
| Asset bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `1ca96fda` | 0 | PASS valid=180 |

Earlier runs on this branch, for the record: tier 2 at `2cdeb05e` passed 81/83; the two failures were the stale specification hash. One later run was spoiled by a desktop lock left by a run the agent had stopped; the lock was removed and the run repeated.

The pull request description records the verification groups run on the final head after the document commits.

## Known gaps

- The hub rig page has no item-condition selector, and the hub status label slightly overlaps the Body label (both from 261219-m5e, not in this task).
- The exit collection releases what is unreachable when the game root leaves the tree. A wrapper still reachable at that moment is collected later.
- The hub image judgments of tier 3 are open for the creator, as before.

## Windows build

A release export of `1ca96fda`, made by the packaged-game case of the tier 2 run, is kept in the main checkout at `.local/builds/261220-r7k-rig-followups/` (`KingdomZombies.exe`, `KingdomZombies.pck` and the `data_KingdomZombies_windows_x86_64` folder; keep the three together). Started once: the process was still responding after 12 seconds.

The creator asked for a rule on where game builds go, and this task added it: a build is made only when the creator asks, in the main checkout's `.local/builds/<task>-<name>/` ([workspace cleanup](../../../docs/workflow/cleanup.md#game-builds)). Builds are not kept: the cleanup command deletes that folder like other `.local/` entries. `workspace-paths.cjs` resolves it.
