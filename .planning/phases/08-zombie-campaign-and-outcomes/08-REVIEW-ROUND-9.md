# Review round 9: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `9e3b815b9962fc7d8a1fc2d72abd250ba6a17c1d`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 9, lane L01: the row of the retaliation hears a step in every course of the fight

- Commit `9e3b815b`, scope `9fc5802a..9e3b815b` (package 15: `180e1891`, `676c4def`, `9e3b815b`), read together with `d9beeb79`.
- Result: **no finding.** The result of R8-L01-01 is **accepted**. Two suggestions, see section 4.
- I started no build, no engine, no game and no window.

Short names: `S/` is `src/godot-game/tests/scenarios/`, `V/` is `src/godot-game/tests/verification/`. Distances are from the player, in units of 1/1000 u.

#### 1. What was read

- **Completely:** the diff of the code; in `S/campaign-headless.cjs` `retaliation`, `followSteps`, `silentWalker`, `farSteps`, `heardFar`, `carcassLayer`, `pictureSpan`, `waitAudit`, `watchTo`, `freshAudit`, `stream`, `reading`, `auditLines`; the self-tests `FollowSteps_...` and `FarSteps_...`; `CrowdBudget`, `CrowdSteps`, `FoundationAppearanceCrowd`, `SoundVoicePool`, `SoundVoices`, `SoundSteps`; the row in `08-SCENARIOS.md`; the changes of `08-REVIEW.md` and `08-RENDERED-EVIDENCE.md`.
- **In part:** `CrowdStepsTests` (the test of the sounds at every distance, and the names of the others), `CrowdBudgetTests` (names and data only).
- **Records, every complete one:** the row in `50077b86`, `5c42ee84`, `8ad30b04`, `1569122d`, `c0cd76c9`, `c2f5993b` and `37ceca95`, and all 20 parts of the solo process of `69ca23ec` (117,036 records).

#### 2. R8-L01-01: accepted

I ran the real `followSteps` and `farSteps` over the records of six passes, each 40 times with other times of the audit rows. That is 240 replays for each line. The column "End" is from the replay without changed times.

| Steps that do not count | Result | End of the watch, in ms |
| --- | --- | --- |
| None | 240 of 240 pass | 45,861 to 47,221 |
| Those of the first zombie, `zombie-000004` (the case of the finding) | 240 of 240 pass | 53,048 to 76,005 |
| All of the right side | 240 of 240 pass | 75,231 to 77,039, by a step on the left |
| All of the left side | 240 of 240 pass | as in the first line |
| All zombies | 240 of 240 fail: `no zombie without a figure was heard` | about T0 + 101,000 |

- All parts of the asked repair are there: the wait ends with a step or with the time, the border is 38,000, and both sides count. The new self-tests cover both ends of the wait.
- The failed run `69ca23ec` cannot be replayed to its end, because its records of this row stop at 47,934. `farSteps` still says `no zombie without a figure was heard` about them, which is right.
- **Limit of the proof:** no live run met the case. In both passes on `9e3b815b` the first zombie was heard, so the loop ran once. The case itself is proved by replay only. After the first watch the records have steps of 500 to 1,000 ms, where a new run would take 100 ms.

#### 3. Answers to the questions

**Can a real fault of the game pass now that did not pass at `55d53b29`?** Yes, two courses, and the C# tests cover them well enough.

| Fault | At `55d53b29` | Now | What else catches it |
| --- | --- | --- | --- |
| No zombie without a figure is heard | fails | fails | `Sounds_EveryDistance_AreThoseOfAFigure` in `V/CrowdStepsTests.cs` |
| Only the first zombie, a runner, is silent | fails | **passes** in all replays | In part, see below |
| Only the right side is silent | fails | **passes** in all replays | The same C# test asks both sides at every distance |
| Only the left side is silent | passes | passes | The same |
| A figure never appears | fails | fails, a little later at most | not looked for |

The column `55d53b29` comes from reading its code: it watched the right side only, for 3 s, and in no recorded run was another zombie heard in that time. It judged one zombie, and so it failed a healthy game too. No C# case has a fast zombie. But a survivor who goes faster is tested, the legs are the same code, and `SoundSteps.Step` gives a zombie one cue for both gaits. So I report no finding. Suggestion 1 makes the row stronger.

**Is the changed count judge right?** Yes.

- `CrowdBudget.Builds` allows the first figure of each frame at any time, and the nearest come first. A record is at least one frame, so the number of people who wait falls by at least one per record. One person alone gets no allowance (`gone - 1`).
- It is narrow. The allowance exists only after two or more left `Far` between two records. In `37ceca95` it is needed once: at 97,699 three were followed, two were in `Far`, and four could wait.
- It does not hide a missing figure for long. I added one person without a figure to `37ceca95` from 97,699 on: the judge refuses at 98,940. The other slack, people between 27,000 and 31,000 or between 47,000 and 49,000, was there before.
- In the seven passes the judge accepts every record from about T0 to the end of the row, not only those up to the end of the watch.
- **Who else calls it:** nobody. `farSteps` is used in this row and in the self-tests. It would not fit other rows as it is: at the start of a run people appear near the camera without being in `Far` before.

**Can a healthy game break the rule of the silent zombie?** Not in this row, by the records.

| Records | Longest silent way in small steps |
| --- | --- |
| This row, eight runs | 1,040 (`c2f5993b`, `zombie-000004`). The other seven: 500 to 640 |
| Other solo rows of `69ca23ec` | 990 or less, with one exception |
| Second part of `campaign.headless.defenders` | 6,996, and four more zombies over 3,000 |

- The exception does not concern this row. There the player walks towards six zombies with about 3 u per second, and the rule counts his way too. In `retaliation` he stands still: his place never changes after T0 in the six passes where I checked it.
- Blocked, or at the wall: no way, so no refusal. A jump of the clock over 250 ms starts the count again. Behind the edge of the hearing: the count starts at 38,000 at the earliest.
- Limits of the sounds: at most four `zombie.step` sound at once, and a clearly nearer one wins. This needs several zombies close together. Here they come one by one, and at most six live in the whole world.

**Can the row wait for ever or run out of its 60 s?** No. Every wait ends at T0 + 100,000. I measured the real time of each kind of step and added it up:

| Course | Seconds for the row |
| --- | --- |
| Five recorded passes, measured (`50077b86`, `5c42ee84`, `c0cd76c9`, `c2f5993b`, `37ceca95`) | 35.1 to 38.4 |
| First zombie silent, end at up to 76 s, estimated | about 35 to 41 |
| Nobody heard until T0 + 100,000, estimated | about 44 to 46, then its own message |

A much higher load of the PC than in these runs could still use up the 60 s, as in every row.

**Is `08-SCENARIOS.md` right about the row?** Yes. The border, both sides, the end at T0 + 100,000 and the 3 u agree with the code. Its sentence about a silent zombie is true, but on the right side the archers leave it almost nothing to judge, see suggestion 1.

**The self-tests:** 9 of 9 pass with the filter FollowSteps, FarSteps and CarcassLayer. They cover the count with a real case, the late first step, the early death, the long step of the game, both sides, and both ends of the wait.

#### 4. Questions and suggestions (no findings)

1. **The rule of the silent zombie can hardly refuse the zombie that the row is about.** The archers kill the runner at 34,070 to 35,768. With all its steps muted, its longest way in small steps was 1,360 to 2,232 in the seven passes, and the rule asks for 3,000. Two things together would help: small steps from about 40,000 on, and `SilentWay` at 2,000. With small steps from 38,000 on, the muted runner would come at least 2,232 in every recorded run, and the longest healthy way is 1,040. With 2,000 alone the rule names it in one of seven. This is a wish for a stronger check and not needed for the repair.
2. The comment at `silentWalker` could say that the rule holds only while the player stands still. Whoever uses the judge in another row would get wrong refusals, see `defenders` above.

#### 5. Checks

| Check | Result |
| --- | --- |
| `extract.cjs`: what `pictureSpan` keeps, from the frames of eight runs | Done, no record was dropped because of its clock |
| `replay.cjs`: the real functions, five kinds of muted steps, 40 times each | Section 2 |
| `silent.cjs`: longest silent way in every part | Section 3 |
| `muted.cjs`: how far each zombie comes in small steps | Suggestion 1 |
| `cost.cjs`: real time of the row, a figure that never appears | Section 3 |
| `node --test campaign-drivers.test.cjs`, filter FollowSteps, FarSteps, CarcassLayer | 9 passed, 0 failed |

**Proved:** the behavior of the real functions on the records, the numbers above, and who uses the functions.

**Assumed:** that a new run with small steps after the first watch behaves like the replay, and the time of the row in the courses that nobody has seen live.

**Not looked at:** `850d6e08`, `b619d299`, and the frames of the LAN processes. I tried no broken copies of the new code against the self-tests.

The scripts are in `.local/temp/review-round-9/L01-try/`. I deleted the extracted records; `extract.cjs` makes them again. No tracked file changed.
