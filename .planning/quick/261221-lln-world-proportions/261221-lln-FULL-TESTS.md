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

### Hub capture judgments

These are AI inspections by Claude, not the creator's acceptance. The run's own report keeps them as `pending-review`. Tested commit `d5a10dcc7846e7f5e8f90e67ccbb9496567e4189`, invocation `0afc759d-fc81-4330-80c1-cc61f9fad261`. The images are `rendered.hub-smoke-<checkpoint>.png` in `.local/runs/asset-pipeline/3daa566d-89a6-4b81-843d-e878aa141d5f/hub/`, which is local output and not kept after cleanup.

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
