# Quick task 261221-lln: full test runs

The creator asked for every non-window check and then every window check on the branch. This record lists the runs, the failures found and their causes. None of the failures came from the proportion change; no game code changed after the reviewed commit `8862f739`.

## Non-window runs

| Run | Revision | Selected | Passed | Result |
| --- | --- | --- | --- | --- |
| `cd6e6f9c` | `3ceff624` | 110 | 56 | 53 blocked, 1 failed |
| `f32d4a5a` | `f9caff7d` | the 54 above | 53 | 1 failed |
| `9c77efe1` | `c3060504` | 110 | 109 | 1 failed |
| `c25d706f` | `ab2ee43f` | `export.portability`, `basic.repository` | 2 | passed |

## Window runs

| Run | Revision | Selected | Passed | Result |
| --- | --- | --- | --- | --- |
| `0afc759d` | `d5a10dcc` | 64 | 63 | 1 failed |
| `96ec8f20` | `c7fd1f7d` | `heldout.H18`, `rendered.hub-navigation`, `basic.repository` | 3 | passed, the capture judgments pending in the report |

Together every one of the 110 non-window and 64 window checks has passed on this branch. No single run passed the complete set, and the full set was not repeated after the last two time limit changes.

### Hub capture judgments

These are AI inspections by Claude, not the creator's acceptance. The run's own report keeps them as `pending-review`. Tested commit `d5a10dcc7846e7f5e8f90e67ccbb9496567e4189`, invocation `0afc759d-fc81-4330-80c1-cc61f9fad261`. The images are `rendered.hub-smoke-<checkpoint>.png` in `.local/runs/asset-pipeline/3daa566d-89a6-4b81-843d-e878aa141d5f/hub/`, which is local output and not kept after cleanup. The ten captures of run `96ec8f20` are byte-identical to these.

| ID | Checkpoints | Finding |
| --- | --- | --- |
| P1 | `source-details`, `category-6`, `category-7` | Meets the expectation. The details show the source record of AN-01, and the status reads "Partial" with acceptance pending. |
| P2 | `category-0`, `category-3` | Meets the expectation, with one known flaw: the title shows "ù" in place of the dash, as "KingdomZombies ù Resource inspection". The title text dates from before this branch. |
| P3 | `category-1` to `category-4` | Meets the expectation. Categories, result counts and controls agree with the selected resource, and unaccepted content is labelled as pending. |
| P4 | `death-step`, `death-retired` | Meets the expectation. The death step shows one small mark, no blood and no body parts; the retired state is empty. |

## Causes and repairs

1. **53 asset checks blocked with `CASE_MODULE_CONFLICT`.** Case discovery compared file ids as JavaScript numbers. Two NTFS ids that differ by one (14355223812396427 and 14355223812396428) round to the same number, so two different modules looked like one file. It now reads the ids as big integers. `source.case-discovery` has controls for two near ids and for a real duplicate.
2. **`verification.runner` failed on different tests in each run.** Its child processes had 1.8 s to start and finish, which a busy PC exceeds. The limits are now hang guards of 5 to 30 s. Only the timeout test itself keeps a shorter child limit.
3. **`asset-pipeline.appearance.crowds` crashed at engine exit with 0xC0000005.** A finalizer ran during the engine's shutdown. One built harness project from `f9caff7d` ran 60 times: 16 of 30 runs crashed unchanged, 0 of 30 with a collection in `_ExitTree`. See [engine defects](../../../docs/workflow/engine-defects.md#finalizer-crash-at-engine-exit).
4. **`asset-pipeline.export.portability` hit its 15 s launch limit.** The launch was slow, not stuck. The last observation arrived correct at 14.1 s, and the limit ended the process before it could exit. The same package took 6.8 s one minute earlier; the previous run's build took 6.7 s. Two other sessions and a virtual machine were using the PC; which of them slowed this launch is not known. The limit is now 45 s.
5. **`asset-pipeline.heldout.H18` failed with `RENDERED_HELPER_DEADLINE`.** Every click or key press of these tests starts a PowerShell process with a 12 s limit. One click exceeded it. Another checkout had started a test run with many builds on the same PC at 03:14:43, about 25 s earlier. The same game process answered normally afterwards, the reset after the failure passed, and the other 1,237 inputs of the same launch were acknowledged. The limit is now 30 s, inside the unchanged time budget. The last input before a normal close may take 12 s instead of 3 s. All 18 cases of that launch share one budget of 2,660 s and this run used about 2,595 s, so a full window run needs a PC that is not busy with other builds.

## How to reproduce

From the checkout root, with `KZ_GODOT` set as [setup](../../../docs/workflow/setup.md#godot) describes and no other builds running on the PC:

1. Non-window checks: `node src/godot-game/tools/game-tests/check.cjs --tier 1` and `--tier 2`. Expect every required check to pass; together they take about an hour.
2. Window checks: write a review file whose `revision` is the full id of `git rev-parse HEAD` and whose `status` is `clean`, keep the desktop free, then run `node src/godot-game/tools/game-tests/check.cjs --tier 3 --review FILE`. Expect 64 passes and the hub captures pending review. It takes about 75 minutes.
