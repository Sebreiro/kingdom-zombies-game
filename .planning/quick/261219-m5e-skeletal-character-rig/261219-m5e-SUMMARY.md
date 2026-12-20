---
phase: quick-261219-m5e
plan: 01
subsystem: character-presentation
tags: [animation, skeleton2d, animationtree, svg, camera, inspection-hub, content-index]
status: complete
requires: []
provides:
  - "Skeletal rigs (Skeleton2D, AnimationPlayer, AnimationTree) for all eight humanoid bodies, driven by the game clock"
  - "Code-generated vector character art and the generator tool that writes it"
  - "World drawn 2.5 times larger (32 units visible)"
  - "Inspection hub rig pages; the pixel character pipeline is deleted"
affects:
  - src/godot-game/tools/character-rig
  - src/godot-game/game/foundation/rig
  - src/godot-game/game/foundation/world
  - src/godot-game/game/inspection
  - src/godot-game/game/assets/characters/rig
  - src/godot-game/game/content
  - specs/0.1/initial-spec.md
  - docs/workflow/engine-defects.md
tech-stack:
  added: []
  patterns:
    - "Rig scenes are generated text; the game positions every clip by a seek value on the game clock"
    - "Resources from the engine cache are shared; a holder drops them and disposes only what it built"
    - "The inspection hub collects and waits for finalizers when its last session closes"
key-files:
  created:
    - src/godot-game/tools/character-rig/generate.cjs
    - src/godot-game/tools/character-rig/docs/README.md
    - src/godot-game/game/foundation/rig/RigActor.cs
    - src/godot-game/game/foundation/rig/RigMotion.cs
    - src/godot-game/game/foundation/hud/WorldCamera.cs
    - src/godot-game/game/inspection/RigPreview.cs
    - src/godot-game/game/inspection/building/BuildingTextures.cs
    - src/godot-game/tests/verification/RigMotionTests.cs
  modified:
    - src/godot-game/game/foundation/world/FoundationActorArt.cs
    - src/godot-game/game/foundation/RootScene.cs
    - src/godot-game/game/inspection/HubResources.cs
    - src/godot-game/core/content/CompletedIndexReader.cs
    - specs/0.1/initial-spec.md
    - docs/workflow/engine-defects.md
decisions:
  - "Skeleton2D + AnimationPlayer + AnimationTree, advanced manually on the game clock (creator's choice)"
  - "World zoom 2.5 about the ground line (creator's choice)"
  - "All eight humanoid bodies in this task; the pixel character pipeline removed in the same pull request (creator's choice)"
  - "Rigs authored at 128 rig pixels per world unit, scaled down in the game; facing by mirroring"
  - "Gait follows the real speed, so the survivor's normal 3 u/s shows a jog"
  - "Rigs outside the view keep their last pose and are not animated"
  - "Death collapse time is the corpse document's value (0.7 s) for the game and the hub"
  - "The hub forces one blocking collection at its last close, so no texture is finalized during engine shutdown"
metrics:
  started: 2026-12-19T12:00:00Z
  completed: 2026-12-20T03:30:00Z
  duration: about 15.5 hours
commits: 30 code commits up to 01a2734f, then document and binding commits
plan_head_before: 3a059ae0
plan_head_after: 01a2734f
---

# Quick Task 261219-m5e: Skeletal character rigs, vector characters and a closer camera Summary

Every humanoid in the game (the survivor body and the seven zombie bodies) is now one skeletal rig instead of stacked pixel sprites. A generator tool writes the art (SVG), the skeleton, the skinned meshes, the animation clips and the animation tree; the game poses each rig from the game clock. The world is drawn 2.5 times larger. The old pixel character code, sheets and inspection pages are deleted.

The plan and the decisions taken on the way are in the [plan](261219-m5e-PLAN.md).

## What was built

| Part | Result |
| --- | --- |
| Generator | `src/godot-game/tools/character-rig`: `generate.cjs --write` writes 8 rig scenes, 8 SVG sheets, the arrow sheet and the body, fit, clip and bow documents; `--check` compares them with the tracked files |
| Rig | `Rig` root, `Skeleton` (Skeleton2D), `Art` (skinned Polygon2D layers, equipment layers hidden until worn), `Clips` (AnimationPlayer), `Tree` (AnimationTree, manual process) |
| Clips | idle, walk, jog, run, jump, 15 strikes, bow hold and drawn for each hand, hammer, chop, carry, reach, eat, spit, sit, gather, death, flinch |
| Game | `RigMotion` turns the published actor state into seek values; `RigActor` applies them; the upper body acts over walking legs; rigs outside the view are not animated |
| Camera | `WorldCamera.Zoom = 2.5`; 32 units visible; labels, cues, clicks and aim converted |
| Inspection hub | Rig pages with body, animation, facing and equipment controls; corpses and crowds show frozen rigs |
| Content | Rigs delivered through the content index; validators accept vector sheets and rig scenes; pixel body sheets deleted |
| Specification | Section 17.1 added to `specs/0.1/initial-spec.md` |

## Review

Separate read-only reviews covered the whole branch (`dev...785f5b6c`) and then each later range up to `01a2734f`. No blocker or major finding is open.

Fixed after the whole-branch review: bow aim range narrowed to 75 degrees (now 90, as the arrow flies), the hub rig page kept an old error, the off-screen test used the previous frame's camera, a hard-coded collapse time, a README unit and a loose vector sheet check. A failure found by the headless check was fixed too: the inventory could not be built in a new game after the camp window had been opened, because two holders disposed the same cached scene.

Fixed after the follow-up reviews and the first full runs:

- Two Phase 7 solo drivers assumed the old camera: the hunter left the view and the arrow loop ended on the wrong row.
- Following an actor that had left the world is now tested.
- **Hub exit texture leak.** `asset-pipeline.content.census` failed in about half of its runs: the engine reported one leaked texture when the inspection hub exited. Cause: wrappers left to the .NET garbage collector were released by the finalizer thread during engine shutdown. The hub now disposes what it holds and runs one blocking collection at its last close. Measured 0 leaks in 80 runs on four builds (before: 9 of 14). The mechanism, the evidence and the limits are in [engine defects](../../../docs/workflow/engine-defects.md#hub-exit-texture-leak).

## Checks

All commands run from the repository root with `KZ_GODOT` set to the pinned Godot 4.7.2 console executable. The code head is `01a2734f`; later commits change documents and bindings only.

| Check | Command | Revision | Exit | Result |
| --- | --- | --- | --- | --- |
| Pull-request set | `node src/godot-game/tools/game-tests/check.cjs --pr` | `01a2734f` | 0 | PASS 4/4 |
| Documentation group | `... check.cjs --group verification.docs` | `01a2734f` | 0 | PASS 40/40 |
| Rules group | `... check.cjs --group verification.rules` | `01a2734f` | 0 | PASS 365/365 |
| Pins group | `... check.cjs --group verification.pins` | `01a2734f` | 0 | PASS 25/25 |
| State group | `... check.cjs --group verification.state` | `01a2734f` | 0 | PASS 44/44 |
| Tier 2 (headless game, LAN, asset pipeline, packaged game) | `... check.cjs --tier 2` | `01a2734f` | 0 | PASS 83/83 |
| Tier 3 (rendered) | `... check.cjs --tier 3 --review FILE` | `01a2734f` | 1 | NEEDS_REVIEW: 64/64 objective checks passed; the four hub image judgments are below |
| Asset bindings | `node src/godot-game/tools/verification/asset-bindings.cjs --check` | `01a2734f` | 0 | PASS valid=180 |
| Hub exit leak cohort | census driver for effects page, 20 runs per build | four builds, last `01a2734f` | 0 | 0 leaks in 80 runs |
| GitHub "Basic game checks" | Windows 2025 and Ubuntu 24.04 | `01a2734f` | — | both passed |

Earlier full runs on this branch, for the record: tier 3 at `0fa94040` passed 62/64, and the two failing cases (the solo drivers above) passed 2/2 at `748dc228`; tier 2 at `748dc228` and at `d6947d6f` passed 82/83, the one failure being the hub exit leak.

The pull-request set and the four verification groups were run again on the final head after the document commits; the pull request description records that run.

## Hub image judgments

Tier 3 ends as `NEEDS_REVIEW` (exit 1) by design: all 64 objective checks passed, and the runner leaves four judgments on the hub images to a person. The agent looked at the images of the tier 3 run at `01a2734f` (`check.cjs --tier 3 --review FILE`, case `rendered.hub-smoke`) and records what it saw. These are the agent's observations, not the creator's acceptance.

| Judgment | Checkpoints | Observation |
| --- | --- | --- |
| P1: show the actual source route and pending status | `source-details`, `category-6`, `category-7` | The details panel shows the obligation record and its source file; the header shows "Partial", "0/180 accepted" and "acceptance pending" |
| P2: keep the KingdomZombies title and visual identity | `category-0`, `category-3` | The title, the wooden frames and the dark palette are unchanged. The Characters page now shows the survivor rig |
| P3: keep the inspection controls and mechanic presentation truthful | `category-1` to `category-4` | Item, building, UI and data pages are unchanged. The rig page names the body, the clip and the time ("AN-01 · CH-01 · idle · 0.000 s of 3.000 s") and offers body, clip, facing and play controls |
| P4: keep death and blood effects restrained, no dismemberment | `death-step`, `death-retired` | A single small mark during the effect and an empty view after it; no body parts |

The run output, images included, is deleted by the task-end cleanup. Three images were copied beside the Windows build (`screenshots` folder).

## Known gaps

- Arrows start at the archer's feet (a core rule that this task did not change). With the larger picture the arrow visibly leaves below the bow. Moving the launch point to bow height is a core combat change and was left out.
- In the hub, a selected rig humanoid has no outline (the marker still shows); the rig page has no item-condition selector and keeps the nocked-arrow layer when the bow hand is emptied. The hub status label slightly overlaps the Body label.
- The art is placeholder art by design; hand-made rigs can replace the generated scenes if they keep the node, bone, clip and parameter names in the generator README.
- `presentation.json` still records 80 horizontal units; the game does not read it.
- The forced collection runs when the hub exits, not when a game session exits. The same engine report is possible there in principle; it was not seen in any run.

## Windows build

A release export of `01a2734f`, made by the packaged-game case of the tier 2 run, was copied outside the repository to `D:\Work\Games\KingdomZombies-builds\261219-m5e-skeletal-rig\` (`KingdomZombies.exe`, `KingdomZombies.pck` and the `data_KingdomZombies_windows_x86_64` folder; keep the three together). Started once from that folder: the window opened and the process was still responding after 15 seconds. The packaged-game case of tier 2 exercises the same export.
