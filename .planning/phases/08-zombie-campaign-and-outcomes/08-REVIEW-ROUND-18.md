# Review round 18: answers of the reviewers

The texts are copied without a change of their words. Headings stand two levels lower, and paths of the PC are shortened to the repository. Commit: `9bdd366794379fecd8c36a26b6161860c9b5b842`. The results of the findings stand in [08-REVIEW](08-REVIEW.md).

## Review round 18, L01, commit 0e64e2d3 (parent 37e2a3a5)

Result: 1 finding, P3. It does not touch a row of the present passes. The repair is right; the runs can go on.

Read completely: the diff, `CampAudioLedger.cs`, `peopleCase`, `sell`, the cue helpers, `rosterScroll`, `tabMove`, `tabCycle`, `selectRow`, `topUp` in `camp-solo.cjs`. Read in part: `CampaignSounds.cs`, `CampAudioPlayer.cs`, `camp-lan.cjs`, `camp-headless.cjs`, `campaign-*.cjs`, `survivors-headless.cjs` (every place that names a cue or a sound).

#### Findings

##### R18-L01-01 (P3) `camp-lan.cjs:318-328`, `:335`: the four-player purchase has the same race
- Condition: `camp.lan.purchase.four-player` (catalog.json:3701, "planned", Phase 11). Four players leave 4 people at the fire, the guest recruit makes 5, so the host buys 3 recruits to reach the limit of 8. Between two of them there is only `converge`, no wait for the cooldown of `recruit.equip.recruit-appears` (100 ms).
- Measured: `converge` finished 53 and 118 ms of game time after its recruit in 08d25cd2, and 60 and 50 ms in 1a1f52a4. The next click follows at once, so the gap lies near 100 ms.
- Consequence: the game rightly leaves out a cue and `oneCuePerEvent` (`:335`) fails a correct game. The two-player row has one host recruit only (fireside 6, 7, 8), so it is safe.
- State: the missing wait is confirmed from code and numbers; the failure itself is assumed, because the four-player row has never run.
- Repair: before `activate(... 'RecruitButton')` in the loop, wait with `cueSpaced` for the earlier `Recruited` events, as `sell` does. Can go to Phase 11.

#### 1. Is the cause right? Yes, the game is right
- `CampAudioLedger.cs:59-66`: `at - last < CooldownMilliseconds` skips the play. `at` is the `At` of the event (game time), `last` is the `At` of the last play, kept per route ID. A skipped event does not move `last`.
- `events.json`: `recruit.equip.job-assigned`, `money.payment.accepted-payment` and `recruit.equip.recruit-appears` have 100 ms each.
- On purpose: class comment (`cooldown repeats are handled without a play`), `assets-and-resources.md:452` (cooldown/repetition policy), 07-09-PLAN.md:374 and :427, unit test `CampAudioLedger_RestoredOrStaleEvents_NeverReplay` (Dawn at 1000, 1050, 1100 plays the first and the third).
- Red run f1c19dbf, from `frames.ndjson`: jobs at 6057, 7195, 8361, 9501, 9580, 10720, 10809. Without a cue: exactly 11/12 (79 ms) and 15/16 (89 ms). Green run 8a3e9e14: closest pair 107 ms, no cue missing.

#### 2. Is the repair right and complete? Yes
- Both routes: `earlier` holds all `JobAssigned` and `Payment` events, and the longer cooldown counts. The payment of the last recruit is in it too. `Recruited` needs no wait: each recruit waits for its settled picture, 2,000 ms after the event (`camp-solo.cjs:1301`).
- `earlier` is complete: the round before has already asserted its `JobAssigned` and `Payment` out of the same `rows()`. Nothing between two jobs pays (`topUp` only moves money).
- Edge: the ledger plays at a gap of exactly 100, the wait asks for `>= 100`, and the new event is not earlier than the shown time. In both runs every job was committed 15 to 34 ms after the time shown at its selection.
- It cannot hang: game time runs on with the camp window open, and `run.after` ends after 12 s with a named error. Replayed on the recorded frames, the wait is 41 and 33 ms in the red run, 18 ms in the green run, 0 for all other jobs.
- The state holds: the unassigned workers stand Idle at the fire (x -3998 and -3962) from 1.4 s until their job in both runs, and the selection stays. `activate` asks again for an enabled button.
- Self-test: 399 of 399 pass. It can fail for the predicate (`>` for `>=`, `some` for `every`, a wrong cooldown). It cannot see that `peopleCase` calls the wait; see the suggestion.

#### 3. The rest of `peopleCase`: a correct game of the present code should pass
- The red run failed only at `oneCuePerEvent` (`:1369`). So waiter, waiting text, away hunter, its return and the enabled jobs have passed with the present game code (survivor-07 waits, survivor-02 away, back at 29,248 ms).
- `oneCuePerEvent`: with the wait every gap is at least 100 ms. The shift of at most about 0.1 s per job is small against the hunt, which takes more than 15 s.
- `rosterScroll`, `people-roles`, `tabCycle` have not run with the present code. Their driver code is unchanged since 420ea248 (revision of 8a3e9e14), and so are `camp/tabs`, `camp/audio`, `menu` and the audio content of the game.
- Conditions of the last picture, applied to the recorded draws of the People tab: red run draws 880-922, 43 of 43 settled and with a clear action row; green run draws 955-1253, 299 of 299. Nine roster rows in both. The changed hint and z-order do not disturb them.
- This is a judgment from code and records, not a run.

#### 4. The same race elsewhere
Rows without a window: none has it.

| Row | What it asks | Closest pair of one route | Verdict |
| --- | --- | --- | --- |
| camp.headless.clock (`:512-520`) | one cue each for Nightfall, Dawn | one event per route, 600,000 and 900,000 (d97d572a) | safe |
| campaign.headless defeat, victory, LAN outcomes (`outcomeOnce`) | one cue per end | one event per route; 846,014 and 917,062 (69ca23ec) | safe |
| campaign prohibitions | no new cue; portal fall at most once | a skipped cue cannot make them red | safe |
| survivors.headless `hear` | a sound was heard at least once | character sounds have no cooldown, only voice limits | safe |
| other camp.headless and camp.headless.lan rows | no cue | - | safe |

Rows with a window:

| Row | Closest pair of one route | Verdict |
| --- | --- | --- |
| camp.solo.people | 79 ms (red), 107 ms (green) | repaired |
| camp.solo.sales | 130 and 132 ms | has the wait |
| camp.solo.sites | begin 44,550 ms; one mark, one fall, one wood-complete | safe |
| camp.solo.main | wood and metal are two routes | safe |
| camp.solo.night, danger | one Nightfall; danger counts no cue | safe |
| `uiSequence` (tabs, Close camp) | `routeSpaced` waits for the 40 ms | safe |
| camp.lan.purchase | 413 and 444 ms, a change of window and tab between | safe |
| camp.lan.sales | 413 and 424 ms, two window changes and Max between | safe |
| camp.lan.sites | one order, one completion | safe |
| campaign.solo, campaign.lan | one nightfall, one portal fall | safe |
| camp.lan.purchase.four-player (planned) | not run | R18-L01-01 |

#### Suggestion (does not block)
- No self-test notices when the wait is taken out of `peopleCase`; the window row then fails only sometimes. One helper that takes the event kinds and waits, used by `sell`, `peopleCase` and the LAN loop, would be testable with a false peer.

#### Checks and limits
- Run: `node --test camp-drivers.test.cjs` 399/399; own read-only scripts in this folder (`gaps.cjs`, `people.cjs`, `replay.cjs`, `roles.cjs`) on f1c19dbf, 8a3e9e14, 08d25cd2, 1a1f52a4.
- Not run: build, engine, window, `check.cjs`. The headless rows were judged from their evidence files and the code; the 4.7 GB record of 69ca23ec was not read through.

## Second commit, 9bdd3667

No new finding. R18-L01-01 is repaired.

- `peopleCase`: the same wait as before, with the same two kinds and cooldowns. `before = run.last(peer)` is read after it, so the press is judged from a draw past the cooldown.
- LAN loop (`camp-lan.cjs:319`): the wait comes before `now = run.last(host)`, so button, money and population are read fresh. `rows.host` is the reader function that `cuesReady` expects. It is complete: `run.committed` and `converge` have both seen a host frame with the last recruit before the next round.
- First round: `earlier` holds the recruit and the payment of the guest. They are 413 and 444 ms old at the host recruit in the records, so the wait normally ends at once. It also covers `Payment`, which `:335` does not ask for; that is harmless.
- Last round (fireside full): at most about 100 ms of waiting, then the loop ends as before. The two-player row should therefore still pass. Judged from code and records, not run.
- Self-test, judged by reading, no mutation was run. It fails when the wait is empty, when `>=` becomes `>`, when the cooldown is wrong, when events of another route count, or when the draw is not returned.
- It does not fail in three cases: `Math.min` for `Math.max` (all these routes have 100 ms), a helper that reads only the first kind of a list (both events of the sample have the same time), and a caller that drops its call. Suggestion only: give the Payment of the sample a later time than the job.
