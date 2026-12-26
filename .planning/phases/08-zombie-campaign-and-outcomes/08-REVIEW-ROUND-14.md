# Review round 14: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `9c027374bbb6b9d3de5a2c4b76ca74f673693d4e`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 14, lane L01

Commit 9c027374 "test(08-42): judge the early recall by every record, not by one place", parent a441e86e.
Files of the commit: `campaign-headless.cjs`, `campaign-drivers.test.cjs`. I read the diff, the whole function `returns`, its helpers and the game rule (`RallyActions.Recall`, `AssaultProgress`, `AssaultDuty`). I did not read the two files completely; the change touches 5 places.

**Result: the change is accepted.** No finding in the change itself. One finding (P3) from question 4, in an older line of a window row.

#### Findings

##### R14-L01-01, P3: the LAN rally row recalls the squad 0.5 u outside, so the state for its two pictures lasts about 0.28 s

- Place: `src/godot-game/tests/scenarios/campaign-lan.cjs:418-419` (limit `CampLeft - 500`), used by the pictures `returning` at `:426`. The same limit is in `campaign-solo.cjs:578-579`, picture `returning` at `:584`.
- Cause: the squad needs as long for the way home as the farthest member was outside. The rows recall as soon as one member is 0.5 u outside. `picture` (`survivors-rendered.cjs:528-537`) sees the state, asks for the image and then wants the state to hold still. If it does not, the row is red with "changed before its image".
- Numbers from the only two passing window recordings that I found:

| Row, run | Farthest member at the recall | State Returning lasted | Picture after the start of the state | Rest |
| --- | --- | --- | --- | --- |
| campaign.lan.rally, 10790e6e, host | 0.844 u | 268 ms (host time 283) | 93 ms | 175 ms |
| campaign.lan.rally, 10790e6e, guest | same | 276 ms | 88 ms | 188 ms |
| campaign.solo.rally, 5e347262 | 1.415 u | about 470 ms of host time by the way; the driver ended it earlier with its own step | 75 ms | about 395 ms |

- Comparison: in the red run of today the gaps between records were p95 244 ms, maximum 275 ms. One such gap between recall and picture uses up the LAN margin. A slow PC also makes the recall later and so the way home longer; that helps, but not when the gap comes after the recall.
- Consequence: a correct game can turn the LAN row red on a loaded PC. It cannot hide a fault.
- Confirmed: the times and places. Assumed: that the row really fails under load; no recording shows it.
- Repair: a larger limit, for example `CampLeft - 3000`. It gives 0.8 s more way home and costs about 0.8 s. It does not have to stop the window run if the PC is quiet.

#### Question 1: is the row weaker?

No.

- It proves: every complete record between the send and the end names the state Out, no member outside the border, no member in the state Defending; and the record after the last one of the order says None without an order. This is the case "called back before anybody was outside".
- The old check looked at one record, before the recall, and said nothing about the time until the recall. The new one covers this time. The old assertion after the recall (None, no order) and the later one ("the short order never returned") are still there.
- A wrong game that passes now and failed before: none that matters. The old check could only fail on the places of the members, 3 u inside, and a member between 3 u and 0 u inside is correct. A jump or too much speed is still caught by `noJump` for all members at the end of the row.
- A correct game that fails now: a member who really crosses before the recall (question 3), or one who fights for a moment and stops before the recall. In all six recordings the first record of the order has no zombie in the world, and all eight members were Assaulting in every record.
- `isAway` uses the same limit as the game: `AssaultProgress.Back` counts the border itself as inside, `isAway` wants strictly more than the border.
- Records with the same host time: `armySpan` keeps the newest. It can only replace a record of the same moment. With one single moment between send and recall the judge would say "was never seen", so it fails and does not pass. The two audit reads keep them at least 200 ms apart.
- Order of the reads: `rallyCommand` waits after the receipt for `freshAudit`, so at least 100 ms of records and one more frame are on disk. `span.rows()` pulls the file first, so a record with None after the last Out is there. In all five complete runs the record of the receipt of the recall was already the first None record (host times 56087, 55100, 55042, 55086, 53859, equal to `recall.at`). No record with Returning lay between.
- Unknown members would give `Away` 0 without a word, but the audit row with the order is certain after the send, and line 3942 wants all three orders in the audit.

Broken input that I gave to the judge: one Returning record, a crossed member, a last record Out, all refused. Two inputs pass; see the suggestions.

#### Question 2: replay over the recordings

Script `L01-try/replay.cjs`, with the real `returnRows` and `endedInside`. For the red run the recall never came, so only the part up to the failure can be judged.

| Run | Records of the order | Away | Judge |
| --- | --- | --- | --- |
| 1c57b55a (repeat) | 33 | 0 | pass |
| 69ca23ec | 36 | 0 | pass |
| 850d6e08 | 32 | 0 | pass |
| b619d299 | 49 | 0 | pass |
| b845b9b4 | 26 | 0 | pass |
| 187c8e4a (red) | 29 | 0 until host time 56131, 1 from 56276 | no recall in the data, so "ended" cannot be shown |

At the failed assertion of the red run (host time about 55281, survivor-16 at -22017) nobody was away. The driver stopped there and the squad walked on, so the replay to the end gives a true example of the message: `assault.left.1 had 1 members away at 56276`.

#### Question 3: margin

- First member at the border after the send, at 3 u/s: 1318 ms (red run), 1482, 1366, 1704, 1382, 1445 ms.
- Used until the recall: 325, 355, 324, 356, 321 ms of host time on a quiet PC.
- Red run: I took its real record times and modelled the steps (two audit reads, then about two frames for the recall): 466 to 793 ms, median 546. So at least 525 ms would be left under the same load. This is a model, not a recording.
- The old limit was reached after 318 ms in the red run, the new one after 1318 ms. The fixed part is 200 ms, the rest is about five frames; a crossing needs about 200 ms per frame over the whole time.
- If a member crosses, the message names the order, the number of members and the host time. The state Returning comes with `Away` above 0 and gives the same message, because this check comes first. It does not say that the driver was late. That is acceptable.

#### Question 4: the same pattern in other rows

- `campaign-headless.cjs:3917` (all outside 13 s after the send): 33.0 to 34.0 u over the limit in five runs, and load makes it larger. Safe.
- `campaign-headless.cjs:3779`: the expectation follows the place that was read. Safe.
- `campaign-headless.cjs:2644`: the limit grows with the time between the records. Safe.
- `campaign-headless.cjs:2689` (a zombie still more than 40 u away after the first exit): read once while they walk. I did not measure it, so I report nothing. It is not a window row.
- `campaign-lan.cjs:419` and `campaign-solo.cjs:579`: finding R14-L01-01.
- The other assertions in the solo and LAN files that I looked at compare places after a walk, or places of somebody who stands.

#### Suggestions (no findings)

1. "It ends at once" is not measured. An order that stays Out for 90 ms after the recall and then ends passes. The old check had the same gap. `recall` returns `at`; the end record could be compared with it (equal in all five runs).
2. The judge does not look at `Away` in the end record. An order that ends while a member crosses in the same step passes. `end.Away === 0` would close it. The case needs a crossing in exactly this step.

#### Checks

- `node --test campaign-drivers.test.cjs`: 147 of 147 pass.
- Replay, broken inputs, margin model and window times: scripts in `.local/temp/review-round-14/L01-try/`.
- Not done: no game run, no build, no `check.cjs`. I have not seen a run of the row with the new code. I did not search the older window recordings for red rally rows.
