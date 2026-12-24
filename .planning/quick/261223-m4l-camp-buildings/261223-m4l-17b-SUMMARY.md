---
phase: 261223-m4l-camp-buildings
plan: 17b
subsystem: rig
tags: [rig, foraging, sound, animation]
status: complete
requires: [261223-m4l-16b, 261223-m4l-17]
provides: [clip forage on all eight bodies, dig beat in the ground, dig sound on the drawn contact]
key-files:
  created: [src/godot-game/tools/character-rig/forage.test.cjs]
  modified: [src/godot-game/tools/character-rig/lib/actions.cjs, src/godot-game/tools/character-rig/lib/solve.cjs, src/godot-game/tools/character-rig/lib/clips.cjs, src/godot-game/game/foundation/rig/RigMotion.cs, src/godot-game/game/foundation/camp/cues/FoundationCampCueState.cs]
plan_head_before: e67bcec1092d0ed68bcc804a39ebcdd56c8c4d79
plan_head_after: 33f06f150fa2f77be1590422f71043f2c22a6b98
commits: 6
completed: 2026-12-24
---

# Quick task 261223-m4l, row 17b: the forager digs in the ground

**A forager that searches outside the camp now shows its own clip `forage`: it kneels, puts the near hand into the soil twice, drags it to the body, then lifts the hand and looks at it. The hand is 2.9 to 3.4 px under the ground line at both digs on all eight bodies (it was 79 to 86 px above the ground before). The hit of the dig sound falls on that moment within one frame at 60 fps. The strict build passes on the last commit.**

The game was not started and no game test ran. The pose was judged on rendered pictures of the rig, and the timing was calculated.

## Commits

| Commit | Subject | Files |
| --- | --- | --- |
| `94741c94` | Draw a forager that digs in the ground on all eight bodies | rig generator, its tests and README, eight scenes, animation documents, body packs, two asset cases, `game-tests/basic.cjs` |
| `9f5e97e5` | Show the digging clip on a forager and let its sound meet the hand | nine files in `game/foundation`, `RigSamples.cs`, README of the sound tool |
| `9d2236f2` | Bind the digging clip in the field reference and the text pack | `docs/content/fields.md`, `packs/text-data.json`, `packs/compatibility.json` |
| `2d638501` | Close the binding chain after the digging clip | `pack-index.json`, `packs/delivery.json`, `required-cases.json` |
| `a1638e51` | Keep the step text of the work clip case as the catalog had it | `cases/bow-work.cjs`, `required-cases.json` |
| `33f06f15` | Rebind the content index after the restored case text | `pack-index.json`, `packs/delivery.json` |

Nothing was pushed. No planning file was committed. The strict build ran on the tree before the first commit and on the last commit, not on the commits between.

## The clip

3 s, loop, two digs at 0.5 s and 1.2 s, the look at the hand from 2.0 to 2.5 s. A search lasts 20 s, so a forager shows six to seven rounds.

- The solver has a new channel (`F@soil`, `B@soil`): it puts the lowest drawn point of a hand at a given height over the ground, whatever the length of the arms.
- The height of the hips is calculated for each body, so that the near knee rests on the ground.
- `limp: 0.6` takes a part of the hunch from the zombies; without it the head hung on the knee.
- The written scenes always keep the keys at 0.5 s and 1.2 s. Without that, dropping keys moved the first contact to about 0.52 s.

### Height of the hand at the digs

Lowest drawn point of the near hand, measured in the committed scenes. Negative is under the ground line. 128 px are 1 u.

| Body | At 0.5 s | At 1.2 s | Lowest at | Meets the line at | At 0.40 s | At 0.75 s (drag) | At 2.25 s (look) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ch01 | -2.9 px | -2.9 px | 0.500, 1.200 s | 0.463, 1.166 s | 12 px | -1.6 px | 90 px |
| ch02 | -3.0 px | -2.9 px | 0.499, 1.200 s | 0.464, 1.166 s | 12 px | -1.6 px | 90 px |
| ch03 | -2.9 px | -2.9 px | 0.499, 1.200 s | 0.463, 1.166 s | 12 px | -1.6 px | 90 px |
| ch04 (largest) | -3.4 px | -3.4 px | 0.500, 1.200 s | 0.464, 1.166 s | 13 px | -1.8 px | 102 px |
| ch05 | -2.9 px | -2.9 px | 0.499, 1.200 s | 0.463, 1.166 s | 12 px | -1.6 px | 90 px |
| ch06 | -3.0 px | -3.0 px | 0.500, 1.200 s | 0.463, 1.166 s | 12 px | -1.6 px | 90 px |
| ch07 | -2.9 px | -3.0 px | 0.499, 1.200 s | 0.463, 1.166 s | 12 px | -1.6 px | 90 px |
| ch08 (smallest) | -3.0 px | -3.0 px | 0.500, 1.200 s | 0.463, 1.166 s | 12 px | -1.6 px | 90 px |

The gap between the last and the first pose is 0.00 on every body. The tests also hold the feet and the knee still, keep the head clear of the body and limit the joint speed (fastest about 290 degrees a second, limit 450).

### Pictures

- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l17b\forage-strip.png`: ch08, ch01 and ch04 with clothes, helmet and pack, twelve moments, with the ground line. Looked at: it reads as digging and searching; clothes, helmet and pack follow.
- `C:\Users\User\AppData\Local\Temp\claude\s\016140786362\scratchpad\m4l17b\forage-game-size.png`: an earlier render at the size of the game. It was made before the last small change of the hand depth and the kept keys.

## The beat and the sound

- The sound was not remade. In all three `forage.dig` samples the hit is 45 ms after the start.
- The beat comes 50 ms before each dig (`RigNames.DigLeadSeconds`), at 0.45 s and 1.15 s of the clip. The moments of the digs come from the scene (`contact_forage`).
- A script with a copy of the rule gave 40 beats a minute at every frame time tried. Before, it was 60 a minute.

| Frame time | Hit beside the drawn contact |
| --- | --- |
| 7 ms | 5 ms early to 2 ms late |
| 16 and 17 ms (60 fps) | 5 ms early to 12 ms late |
| 33 ms (30 fps) | 5 ms early to 28 ms late |
| 100 ms (10 fps) | 15 to 75 ms late |

The random pitch of the sound (8 % up or down) moves the hit by about 4 ms more. The delay of the audio device is not in these numbers.

## In the game

- `FoundationCampCueState.WorkAction` gives `Forage` for `Foraging` outside the camp border. Berries keep `Gather`.
- `RigHands` shows the clip only while the survivor stands. When it walks or flees, the action ends in that frame and the pose blends out over 0.09 s, as `gather` did.
- What the survivor held in its hands is put away during the clip, as with `gather`.
- `RigBeatKind.Gather` is now `RigBeatKind.Dig`, and only the clip `forage` gives it. `GatherReachSeconds` is gone.

## Checks run, with result

| Check | Result |
| --- | --- |
| `check.cjs --case basic.strict-build` on `33f06f15` | `PASS 1/1 objective checks`, run `ab38b1b1-dbe4-4f79-8004-1049ae4d37bf` |
| `character-rig/generate.cjs --check` | `character rigs: 37 files current` |
| `character-audio/generate.cjs --check` | `character audio: 7 files current` |
| Node tests: rig (`generate`, `forage`), `catalog`, `basic` | 70 pass, 0 fail |
| `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` |
| Row 06 proof, against `e67bcec1` and against `origin/dev` | `ROW 06 PROOF PASSED: count packs support stale`, `stale pins: none` |
| Validators of `animation.cjs` and `bow-work.cjs`, called as functions | bodies, library, bow, work ok; 20 of 20 and 9 of 9 faults rejected |

Two failures on the way: the first self-test run had ch04's knee 2.3 px too high (fixed in the pose), and the row 06 proof stopped with `CATALOG_CHANGED_BEYOND_HASHES` because I had changed a text in the case catalog (put back in `a1638e51`).

Not run: any C# test, any scenario, the native parts of the asset cases, the game and the inspection hub.

## Deviations

- The commit trailer names Claude Opus 5.6, as the session's attribution rule says, not the name in the brief.
- The two new tests are in a file of their own, `character-rig/forage.test.cjs`, not in `generate.test.cjs`, which would have grown to 531 lines. It is registered in `game-tests/basic.cjs`, so `basic.repository` runs it.
- `lib/tree.cjs`, `lib/build.cjs` and `lib/figure.cjs` changed beyond the plan's list (kept keys, outline of the hand).
- The asset cases `animation.cjs` and `bow-work.cjs` list the new clip, because their exact lists would fail without it.
- The beat was renamed from `Gather` to `Dig`.

## What the review of the diff found

- The written scenes had lost the key at the first dig. Fixed, and a test now holds it.
- The test file was over 500 lines. Split.
- A comment in `RigHands` said both hands work; in `forage` only the near one does. Corrected.

## Tests that now state an old fact

By search; none of them was run.

| Row | Place | What to do |
| --- | --- | --- |
| 30 | `RigMotionTests.Clips_HaveTheLengthsTheGameCountsWith` | Still true, but lacks `forage` = `RigNames.ForageSeconds` (3) |
| 30 | `RigMotionTests.Work_FollowsTheActorsOwnClock` and the test above it with `Work(work: "Gather", ...)` | Still true, but lack `Forage` |
| 30 | `CampWorldCueTests.WorldArt_WorkActions_FollowActivityAndReach` | Has no `Foraging` case |
| 27 or 33 | Step text "pose the nine work clips on every body" in `cases/bow-work.cjs` line 484 and `required-cases.json` line 1624 | **Wrong now: there are ten.** Left because the proof allows only hashes to change in the case catalog. Change both together, then close the chain |
| 27 or 33 | Native part of the work case | Now poses 10 clips on 8 bodies: 80 poses, not 72 |

No scenario was found that names the pose, and no test names `RigBeatKind.Gather` or `GatherReachSeconds`.

## For row 30: facts for the pure tests

These replace the facts about the dig in the summary of row 17.

- `WorkAction` for `Foraging`: `Forage` outside the border, null inside, on the border and for a controlled survivor. The test world needs `CampLeft` and `CampRight`.
- `RigMotion` with work `Forage` and movement `idle`: clip `forage`, upper mix 0, full mix 1, both hands hidden. Beats of kind `Dig` at 0.45 s and 1.15 s of each 3 s, none in the first 0.3 s, none on an unsteady frame.
- Work `Gather` gives no beat.
- `SoundCamp` needs a beat `Dig`, the actor id in `Foragers` and movement `idle`.
- `RigFacts.Digs` is required; `RigSamples` sets it to 0.5 and 1.2.

## For the other rows

- **Row 22 (hub):** no code was needed. `RigFigure.Clips()` lists every clip of the rig scene, so `forage` should appear under "Animation clip" for each body. This was read in the code, not seen in the hub. AN-11 still opens with `gather`.
- **Row 35 (look at the game):** watch a forager search, flee and walk home, and listen to the dig with the hand.
- **Phase 8 merge:** Phase 8 also changes `RigActor.cs` and `RigMotion.cs`, in other places than this row. It lets a rig wait and serve another actor; `contact_forage` is read from the rig, so that fits. After the merge run the rig generator with `--write` and close the chain again; do not merge generated files by hand.

## Known stubs

None.

## Self-Check: PASSED

The six commits are on the branch, `forage.test.cjs` and the strip exist, and `git status` shows only the plan and this summary as untracked.
