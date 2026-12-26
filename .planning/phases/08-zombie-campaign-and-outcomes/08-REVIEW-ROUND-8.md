# Review round 8: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `9fc5802a4f7696012c1635213fd5ad6b7dede192`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 8, lane L01: the row of the retaliation follows the next zombie

- Commit `9fc5802a`, scope `55d53b29..9fc5802a` (2 commits, 4 files). Between `11587209` and `55d53b29` only `.planning/` changed: checked with `git diff --stat`, true.
- Result: **one finding, P2.** The stated cause of the failed run is true. But the repair does not work for that case: after the death of the first zombie the row mostly waits in vain and then fails with another message.
- I started no build, no engine, no game and no window.

Short names: `S/` is `src/godot-game/tests/scenarios/`, `V/` is `src/godot-game/tests/verification/`. All distances are from the player, in units of 1/1000 u.

#### 1. What was read

- **Completely:** the diff; in `S/campaign-headless.cjs` the procedure `retaliation`, `followSteps`, `heardFar`, `farSteps`, `carcassLayer`, `pictureSpan`, `waitAudit`, `watchTo`, `freshAudit`, `stream`, `reading`, `auditLines`, `pass`; in `S/camp-headless.cjs` `step`, `sample`, `advance`; the new self-tests; `CrowdSteps`, `FoundationAppearanceCrowd`, `SoundSteps`, `SoundVoicePool`; `CrowdStepsTests` (the three tests about steps); `FoundationInput.Owner` and `MenuKeyTests` around the changed comment; the row and the tables of `08-SCENARIOS.md`; U-105.
- **Records:** the audit rows and the frames of the row in `69ca23ec` (failed), `8ad30b04` and `1569122d` (passed). Of `850d6e08` and `b619d299` (older passes) only the audit rows.

#### 2. The failed run: the stated cause is true

| Host time | Record of `69ca23ec`, player at -1709 |
| --- | --- |
| 42,607 to 43,479 | `zombie-000004`, a runner, comes from 38,219 to 35,869. It is followed (`Heard` is 1). No `zombie.step` of it |
| 43,382 | First audit row within 36,000. The old row began its 3 s here |
| 43,813.5, 43,816.9 and 43,841.7 | Arrows 3, 4 and 2 hit it. All three impacts name `zombie-000004` |
| 43,986 | It is gone. After that `zombie.death` is heard |
| until 47,573 (last audit row) | The next one on the right, `zombie-000002`, a walker, is still at about 45,000. Nobody else is near |

- The missing step is no fault of the game. Between 42,786 and 43,293 the time jumps, and a step that falls into a jump longer than 250 ms makes no sound (`RigMotion.Since`, `RigLegs.Advance`). The game drew only about 180 ms before the jump and 190 ms after it. In `8ad30b04` the same runner was silent for longer and was heard at 44,680, 230 ms before its death.
- So the row had only one zombie to judge, and that one died too early.

#### 3. Findings

##### R8-L01-01, P2: after the death of the first zombie the row waits for a zombie that the archers do not let come, and does not notice the step that it needs

- **Place:** `S/campaign-headless.cjs:2083` (the wait in `followSteps`), with `:2061` (`HeardWay`), `:2080` (only the right side) and `:2172-2177` (the caller).
- **Cause:** `followSteps` asks `heard()` and `open()` only before and after the wait. Inside the wait only one thing counts: an audit row with a zombie on the right between 31,000 and 36,000. The archers shoot exactly at this border. In both passes the later zombies on the right died here:

| Run | 002 | 006 | 008 | 010 | 014 |
| --- | --- | --- | --- | --- | --- |
| `8ad30b04` | 35,532 | 36,462 | not in the list of hits | 38,229 | 35,570 |
| `1569122d` | 35,410 | 36,428 | 35,449 | 38,409 | 38,758 |

  Only some of them are within 36,000 at all, and then for 70 to 350 ms. In the wait, two audit rows are about 700 to 1,500 ms apart, so it mostly sees none of them.
- **Trigger:** the case of `69ca23ec` itself: the first runner dies before a step of it was heard.
- **Consequence:** the wait goes on until its own limit of 120,000 ms, which is longer than `open()` allows (T0 + 100,000). Then the row fails with `CAMPAIGN_WAIT a zombie in hearing after ...`, although the game is right. A step of a zombie without a figure was heard long before: `zombie-000003` on the left at 75,969 and 75,212, 37,197 and 36,820 away. `heardFar` and `farSteps` accept it, but nobody asks during the wait. If a zombie fits only after about T0 + 129,000, the row fails too, because the wave of `ordered` has left the audit rows by then.
- **Proof, confirmed on records:** I ran the real `followSteps` over the audit rows and frames of both passes. The only change: the steps of `zombie-000004` do not count, and the start is the first row after its death.

| Run | `followSteps` as reviewed | The same with the wait that also asks `heard()` and `open()` |
| --- | --- | --- |
| `8ad30b04` | From 45,026 on no row fits. The records end at 140,071 | Ends at 77,162, a step was heard |
| `1569122d` | From 44,256 on no row fits. The records end at 139,106 | Ends at 76,398, a step was heard |

  These records have steps of 1,000 ms after the watch, and the row would take 500 ms. So I also drew the times of the audit rows 200,000 times from the distances that the wait really had. The wait sees a fitting zombie in 16.5 % (`8ad30b04`) and 34.3 % (`1569122d`) of the cases. This is an upper limit for a pass: the zombie then lives only about 50 to 130 ms more, and a step must have been heard.
- **Assumed:** that a live run behaves like the replay. A run with that case would prove it. Nobody has one, see section 4.
- **Why the self-tests miss it:** in `followed` (`S/campaign-drivers.test.cjs:1965`) each wait finds a zombie, and nothing is heard and no time ends during a wait.
- **Repair:**
  1. The wait ends also when a step was heard or the time is over: `wait(({Zombies}) => heard() || !open() || Zombies.some(hears))`. The rest of the loop is right for this: then no zombie is followed, and the loop ends.
  2. Better chances for the small steps: begin them where a step can be heard, at about 38,000 instead of 36,000, and count both sides with `Math.abs(X - own)`. On the left `zombie-000001` came to about 32,800 in both passes, and the judge counts the left side already.
  3. Two self-tests: a step is heard during a wait in which nobody fits; the time ends during such a wait.

#### 4. Answers to the questions

**Does the row still prove what the page says?** Yes, when it passes. "A zombie without a figure is heard walking" is judged by `farSteps`, which has the same conditions and the same texts as before. That a step is not heard twice when a zombie gets its figure is **not** a claim of this row and never was. `Steps_OnTheWayToAFigure_GoOn` and `Advance_FigureOrFarAway_IsNotFollowed` in `V/CrowdStepsTests.cs` prove it (at most one step lost or doubled, never both at once).

**Can the new following hide a real fault?**

| Fault | Result |
| --- | --- |
| No zombie without a figure is ever heard | Not hidden. `farSteps` or the wait fails |
| The first zombie comes into view without a step | The watch ends and nobody new is followed. With the recorded distances the row then fails. See suggestion 1 for the one gap |
| A step twice | Not seen by this row, before and now. The C# tests see it |
| A zombie never comes | Not hidden: the wait fails |

**Can it wait for ever or use up the allowance?** Not for ever: `waitAudit` stops after 120,000 ms of host time. The other two loops stop at T0 + 100,000. By the records, 120 s of game time in this wait cost about 35 s, so the row would fail with its message after about 50 s, below its 60 s. Both passes took 35.8 s and 35.6 s.

**Did something become weaker?** No limit, no judge and no expectation. `heardFar` is the old condition under a name. The 3,000 ms in small steps are still watched from the first zombie within 36,000 on. The lower border of 31,000 is new and right, because below it nobody can prove that the zombie had no figure.

**Can the new self-tests fail?** Yes. I ran them against broken copies of `followSteps`:

| Broken copy | Tests that fail |
| --- | --- |
| No second zombie | TakesTheNext |
| A silent zombie in view does not end the watch | InViewWithoutAStep |
| `open` not asked, outside or inside | TimeIsOver |
| `heard` not asked, outside or inside | Two or three of them |
| No upper border | TakesTheNext, InViewWithoutAStep |
| Every zombie counts as followed | None. Harmless |

**Did a pass meet the case?** No. In both, `zombie-000004` was heard before it died (at 44,680 and 43,045), so the loop ran once. They prove the normal way only. For the case of the failed run the replay speaks against the repair, see R8-L01-01.

**Who shares the changed functions?** Nobody. `followSteps`, `heardFar`, `farSteps` and `HeardWay` are used only in this row and its self-tests. `waitAudit` and `watchTo` are shared but did not change. No window row and no LAN row is touched.

**The comment in `MenuKeyTests`** is right now. It says the same as `FoundationInput.Owner` and its parameter `card`, and the test checks both states. The code of the test did not change.

#### 5. Questions and suggestions (no findings)

1. The page and the comment say that a zombie which comes into view without a step fails the row. Strictly, the row then still watches the rest of the 3,000 ms, and a step of **another** zombie in that time would satisfy `farSteps`. A runner leaves about 1.1 s for this. In the recorded runs the next zombie is 13,000 or more behind, so it cannot happen there. Whoever repairs R8-L01-01 can let `followSteps` return the silent zombie and fail at once.
2. The text of the failure, `CAMPAIGN_WAIT a zombie in hearing`, says nothing about steps. With the repair above, `farSteps` gives its own text again.

#### 6. Checks

| Check | Result |
| --- | --- |
| `node --test campaign-drivers.test.cjs`, only FollowSteps, FarSteps and CarcassLayer | 5 passed, 0 failed |
| `frames.cjs`, `death.cjs`, `zombies.cjs`: the three runs around the first zombie | Section 2 |
| `impacts.cjs`: every arrow that hit a zombie on the right in both passes | Table in section 3 |
| `right.cjs`, `fixed.cjs`: replay of `followSteps`, as reviewed and with the repair | Table in section 3 |
| `monte.cjs`: random times of the audit rows | 16.5 % and 34.3 % |
| `mutants.cjs`: the self-tests against eight broken copies | Table in section 4 |

**Proved:** the cause of the failed run, the behavior of `followSteps` on the records of both passes, the self-tests, and who uses the functions.

**Assumed:** that the archers shoot in a new run with the killed zombie as in the two passes, and the real time of a wait of 120 s.

**Not looked at:** the frames of the two older passes, and the start of the game. `850d6e08` (revision `f18a2794`), with an assumed player place of -1660, shows zombies within 36,000 at 53.5 s and 74 s, about as `1569122d`. For `b619d299` I did not read the place of the player, so I say nothing about it.

The experiments are Node scripts in `.local/temp/review-round-8/L01-try/`. No tracked file changed.
