# Review round 15: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `6bfaa34760c2af2e9ba4d9dc2df0baeda72235d0`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 15, lane L01

Commit 6bfaa347 "test(08-42): give the picture of a returning squad a second", parent 9c027374.
I read the whole diff, both rally rows, `endedInside`, `returnRows`, `armySpan`, `rallyCommand`, `receipt`, `picture`, `converge`, `warriorsCounted`, and the game rule (`RallyActions.Recall`, `AssaultProgress`, `RunCampaign.Settle`, `SessionRevisions.TryPublish`, `RallyOffer.For`). I did not read the five test files completely.

**Result: accepted. No finding.**

#### Question 1: is Returning long enough, and what comes after it?

Long enough. The speed is 3 u/s in both recordings.

| Row | Old recall | Old state | New recall (same delay after the limit) | New way home | Picture came after |
| --- | --- | --- | --- | --- | --- |
| LAN, 10790e6e | 0.844 u | 268 ms | about 3.34 u | about 1.1 s | 93 ms host, 88 ms guest |
| Solo, 5e347262 | 1.415 u | about 470 ms | about 3.9 u, up to about 5.4 u with one long step | 1.3 to 1.8 s | 75 ms |

The new columns are calculated. There is no recording of the new limit. The rest is about 1 s in the LAN row, against 275 ms for the longest gap of the red run in round 14.

- Time limits: the way out takes 0.83 s longer and the way home about as much. The limits are 60 s and 120 s.
- Now all eight members are outside at the recall, so the count on the way can fall from 8 to 0 during the picture. This does not make the picture red: `picture` tests the rule again on the new draw (`State` Returning, `OnTheWay` above 0), not the same number. The count stays above 0 until the last member is back, and that is the end of the order.
- `warriorsCounted`: with a part of the squad back, the sum is right only since 2fa04381 (U-111, returned members are stationed). Both recordings are older than that commit. By the code the sum holds: `Stationed` = free warriors + returned members. Prompt and world agreed in all 492 recorded draws of the first and second squad (220 host, 190 guest, 82 solo), also at the change from 2 to 1.
- The share every 20 s: LAN sends at 81.1 s and solo at 140.9 s of host time, so the next marks (100 s and 160 s) are far away. A share at another time is harmless too: the judge adds both sides, and members of an order are not shared out.
- Prompt `recall` (solo): it comes after the limit, the state is still Out, the key works since a long time. The squad only gets a little farther.
- Zombies: no living zombie in either recording during the order.
- LAN steps after it: `converge` can now run while the squad walks. It looks for one common moment in 15 s, and the headless LAN row already does the same with a returning squad. The contested send waits for a ready squad (120 s), and the refusal picture belongs to the second order. Neither depends on how far the first squad was.
- `window.RecallOutside` is exported and is 3000 in the LAN file (checked by loading the module).

#### Question 2: `recalledAt`

A correct game cannot go red here.

- `Recall` and `AssaultProgress.Close` run in one publication, without a step of host time. So the order is gone in the same state that answers the recall.
- `receipt` takes only complete records, and `armySpan` reads the same complete records. The record of the answer is therefore the first record without the order or a later one, so `end.Elapsed <= called.at`.
- `end.Away > 0` cannot happen in that publication: `Close` wants every member inside and not in a fight, with the same limit as `isAway`.

I ran the new judge over the five complete runs:

| Run | Recall at | First record without the order | Away | Judge |
| --- | --- | --- | --- | --- |
| 1c57b55a | 56087 | 56087 | 0 | pass |
| 69ca23ec | 55100 | 55100 | 0 | pass |
| 850d6e08 | 55042 | 55042 | 0 | pass |
| b619d299 | 55086 | 55086 | 0 | pass |
| b845b9b4 | 53859 | 53859 | 0 | pass |

#### Question 3: self-tests

Yes, they can fail. Both new lines change only the end record, and each wants its own message. Without the new check the judge returns null, and `refuses` fails. My own inputs: an end 1 ms after the recall is refused, an answer after the end passes, a missing `recalledAt` is refused by the shape check.
No self-test holds the value 3000. A smaller value would only bring the old risk back; it cannot hide a fault of the game.

#### Checks

- `node --test campaign-drivers.test.cjs`: 147 of 147. `node --test campaign-window.test.cjs`: 175 of 175.
- Scripts in `.local/temp/review-round-15/L01-try/`: `way.cjs` (way of the squad), `ended.cjs` (new judge over the five runs), `same.cjs` (prompt against world).
- Not done: no game run, no build, no `check.cjs`. No window run with the new limit was seen.
