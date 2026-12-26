---
quick_id: 261223-m4l
row: K
title: Fix row K, close the review of the performance row
status: complete
completed: 2026-12-25
tested_commit: 27538724
plan_head_before: 5fe5ce2f
plan_head_after: 27538724
commits: 5
---

# Quick task 261223-m4l, fix row K: Close the review of the performance row. Summary

**The remembered answers of the gatherers are right: the stronger test found no wrong one.** One real fault came out of K-03: after a restore into a living session a gatherer could act on an old answer. No player can meet it today, because only tests restore into a living session. It is fixed. The other points needed tests, and K-04 needed a small change of the memory. All checks pass on `27538724`; one time budget failed once in a first run (see the run record).

## Commits

| Commit | Point | Subject |
| --- | --- | --- |
| `c11b4a28` | K-01 | test: prove the remembered answers of the gatherers |
| `3c348204` | K-03 | fix: empty the memory of the camp trials on a restore |
| `4022cc0f` | K-04 | fix: drop the unasked answers at the first question of a step |
| `04841ef3` | K-02 | test: prove that a host without guests builds no public world |
| `27538724` | K-05 | test: cover malformed rows, two guests and a late guest |

## Points

**K-01, remembered answers of `GatherDuty.Fits` (review J-R01).**
- Missing: the old test asked with other packs in one step, so it never used an answer of an earlier step.
- Done, in `CampGatherTrialTests`:
  - `Decide_WithAnswersOfEarlierSteps_EqualsAFreshTrial`: for a minute all six gatherers decide in each step with the real things, once with a memory that lives for the whole minute and once with an empty one. Other people get things into their packs, and now and then the pack of a gatherer gets full. More than half of the questions must be answered from an earlier step, and more than 50 of them after the inventory changed. A trial run before the last edit of the test (without the full packs) counted 492 of 558, 90 of them after a change.
  - `Decide_OnlyTheCargoChanges_TriesAgain`: the same things with another cargo give another answer, and back again.
  - `Decide_OnlyTheStashChanges_TriesAgain`: the memory gets a planted wrong answer. The gatherer believes it in the next step, so it really uses old answers. One new thing in the stash brings a new trial and the right answer.
  - The old test stays, with all its cases, as `Decide_WithOtherPacksInOneStep_EqualsAFreshTrial`. It now uses one interval for each step, as the game does.
- Checked by breaking the code: without the comparison of the things three tests fail, without that of the cargo one fails.

**K-02, a host without guests builds nothing (review J-R02).**
- Missing: a test that sees whether the world was built.
- Done: `RunPublicReadTests.PublicWorld_WithoutAGuest_IsNotBuilt`. It reads which run the session built last: none before the first guest, the current one with a guest, and no newer one after the guest left. It fails without `Link.Peers.Count == 0`.
- Choice: the test reads the private field `_publicRoot`, in the same way as the existing test helper reads the session of a coordinator. So the game got no code for the test.

**K-03, the memory after a restore (review J-R03).**
- Wrong: `InstallRunDocument` kept the memory. The saved layout can change an answer while the things are equal: a stack from an older game may hold less than a new one.
- Done: a restore gives the session an empty `CampTrials` (`SessionRevisions.ForgetTrials`). The class comment now says this, and why an answer does not list the saved layout: `ValidInventory` accepts only the same layout object while a run goes on, so only a restore can bring another one.
- Every way to replace a run: `TryRestoreRunSnapshot` is the only one inside a session. Everything else (a new run, a joined game, the fixtures) makes a new `FoundationSession` with its own memory, and a coordinator can start only once.
- Proof: `CampTrialMemoryTests.Restore_IntoALivingSession_ForgetsTheAnswers`, with a restore at the same moment and to an earlier one. Both cases failed before the fix.

**K-04, old answers keep old inventories (review S-1).**
- Confirmed: old answers went only when some trial ran again.
- Done: the memory has two parts, the answers of this step and those of the step before. The first question of a new step throws the older part away. This needs no walk over the answers at all, and it also works for steps that take no time.
- Proof: `CampTrialMemoryTests.Answer_NotAskedInAStep_IsDropped` (steps of 250 ms and of 0 ms). Both cases fail with the memory of `3c348204`.

**K-05, missing cases (review J-R04).**
- Malformed rows: `CampWorkRowsTests.WorkAction_MalformedRow_FailsForTheActorsThatNeedIt`, 11 cases. It gives the pose or the kind of error of nine people, each asked twice with one shared reader and with a reader of its own. What the old reading gave, and the new one still gives:
  - a bad site fails for work at a named site, and for nobody else;
  - a bad actor fails for everybody but a player and somebody who is not in the list of people;
  - a bad plant fails for gatherers whose plant comes after it.
- I also put the old code of `97630a8d` into the test for one run: the same results in all cases. That copy is not committed.
- Guests: `TwoGuests_OfOneWorld_EachGetItWithTheirOwnParts` and `LateGuest_InAFullCamp_StartsWithACompleteState`, both with the camp of 40 people. Its world needs more than one packet, so the parts are covered too.

## Game faults found

1. **Restore into a living session (fixed in `3c348204`).** A gatherer whose old stack was full stayed at its plant, although no more food fitted; a session without a memory sent it to another plant at once. A player would have seen it stand at the plant without a result, for up to 20 seconds, and longer after a restore to an earlier moment. No game code restores into a living session yet, but a later "load game" may.

No other fault. No review trace was wrong. The review expected no real memory growth from S-1; I did not measure it.

## Run record

All on Windows, one at a time, no window. Reports are under `.local/runs/game-tests/`. The runs for each commit were made on its files just before the commit.

| Commit | Command | Result | Report |
| --- | --- | --- | --- |
| `c11b4a28` | strict build and pure tests | 2/2 | `6952a3d0-d5ae-47ac-af35-fbfbef352572` |
| `3c348204` | the same | 2/2 | `407eebaf-cbb7-43b1-8a4d-c33240458b90` |
| `4022cc0f` | the same | 2/2 | `bf4b9bf8-6a7b-4aa0-b33e-b7e1a63bd65a` |
| `04841ef3` | the same | 2/2 | `b3a3e5ba-3dca-4c60-bd72-8f921508538c` |
| `27538724` | the same | 2/2 | `252879ac-20be-4c63-bc66-d9d31c22da96` |
| `27538724` | `check.cjs --pr`, first run | **3/4**, 2120 of 2121 pure tests | `caca52ee-69df-4ac5-9351-9835ddf4f0a2` |
| `27538724` | the failed test alone | passed, 9.1 ms | - |
| `27538724` | `check.cjs --pr`, second run | 4/4, 2121 pure tests | `5d4c19f8-53ea-4558-8e08-0f6517033e58` |
| `27538724` | `node --test .../camp-drivers.test.cjs` | 464/464 | - |
| `27538724` | `--group camp.headless` | 23/23 | `72a6c8c6-15b3-4247-882e-c7d23a6d059e` |
| `27538724` | `--group camp.headless.lan` | 3/3 | `f6809dc6-afbb-4c7e-a9e1-62aeee5b5a82` |
| `27538724` | `asset-bindings.cjs --check` | `PASS asset-bindings valid=180` | - |

The failure of the first `--pr` run was only a time budget: `CampConvergenceTests.Convergence_HundredSurvivorScope_FitsFrameBudget` measured 17.2 ms, and 16 ms are allowed. The same files gave 6.8 ms one run earlier. In the 22 other runs of today that are still on disk it took 5.8 to 12.0 ms. The cause is probably other load on the PC; I did not measure the load during that run.

## Not verified

- No case with a game window ran in this row, as the brief says.
- The frame time was not measured again. The memory does less work for each step than before.

## Decisions for the orchestrator

1. **A stray file outside the repository.** A helper script of mine wrote `C:\Program Files\Git\mut.bak` (6 KB, a copy of `CampTrials.cs`) by mistake. A safety check of the shell refused its deletion, so I left it. It does no harm; please have a person delete it.
2. **The time budget above.** It can fail again on a busy PC. I left the test as it is. In the final pass, repeat it alone before you look for a fault.
