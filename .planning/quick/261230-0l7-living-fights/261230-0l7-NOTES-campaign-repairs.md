# Quick task 261230-0l7: repairs of four campaign cases

Four headless campaign cases failed in the first full run on this branch (run `2d74ee2a`, group `329aae99`). None of
the four was a fault of the game. Each judge or driver knew only the older rule in which a melee blow of a zombie hurts
in the moment in which it begins and in which no blow moves anybody. The evidence below is from that run unless another
run is named.

## Facts added to the audit

`CampaignAudit.cs` (DEBUG only) gives each zombie two more members:

- `Pushed`: the sum of all pushes that hits gave the body so far, in subunits, to the right above zero. It comes from
  the new `RunSurvivor.PushedSubunits`, which `RunImpact.Land` counts. It is not saved and not sent.
- `Strike`: the beginning, the target and the end of the interval of the last melee blow, or null. The public row names
  no target and, since U-22, shows a blow longer than its interval lasts.

`FightAuditTests` proves both, and `CampaignFixtureTests` pins the members of the row.

## campaign.headless.nights

- **Failure:** `waveWalks: zombie-000023 moved from -38350.2 to -39299.5 in 241 ms`.
- **Cause:** a push. The runner lost 44 of its 45 health between the two audit rows and moved 949 subunits away from the
  camp. It had been walking towards the camp. A club has force 3 and a runner weighs 1, so the push is 800 subunits; the
  rest is a walk of 149, less than the 651 that a runner walks in 241 ms.
- **Kind:** outdated expectation. Section 17.15 wants the push.
- **Change:** the judge takes exactly the pushed way off, with its direction, and holds the rest against the walking
  speed as before. A point from the public records has no push of its own; it may lie before or after the pushes between
  its two audit rows, and the audit rows beside it are still compared with each other. The self-test has the numbers of
  this run and refuses the same way without a push, with a push to the other side, and far beyond walk and push.
- **Also changed:** the harm of a wave (`chronicle`) named the zombies whose strike *began* since the last record. It now
  names those whose blow *landed* since then. A blow cancelled in the air harms nobody.

## campaign.headless.defenders

- **Failure:** `contactLimits: 4 strikes at 68312, and zombie-000004 is one too many at survivor-06`.
- **Cause:** the driver counted a blow that only still showed. Zombie 2 began at 67745 and landed at 68195. Its public
  row lasted until 68595, which is exactly the landing plus 400 ms, so its real interval was over earlier. Zombie 4 took
  the free place at 68305. The core counts a zombie only while it cools down or winds up (`ContactSlots`,
  `RunHands.Cooling`), so three zombies struck, not four.
- **Kind:** outdated expectation. The limit of three holds in the game. U-22 made the public row longer on purpose.
- **Change:** `combatSpan` ends a strike at the end of its interval from the audit, or at its landing when that is later,
  and uses the named target from the audit instead of everything in reach. That is stricter than before: a strike with
  two people in reach can no longer be counted at the wrong one. For a strike that the audit does not know yet, the
  public end still counts. A zombie that staggers or lies does not count as waiting for a place.

## campaign.headless.archetypes

- **Failure:** `acidEffect: exposed survivor-20 lost 50.11 health, explained 15.01`.
- **Cause:** the driver explained a loss only by strikes that *began* between two audit rows. Survivor-20 went from 40 to
  4.9 health between 490024 and 490237. The blow of the brute zombie-000023 began at 489502, before that span, and landed
  at 490202, inside it. These 35.1 health are exactly the unexplained part.
- **Kind:** outdated expectation. Since 17.15 a blow hurts when it lands.
- **Change:** a strike explains a loss only in the span in which it lands. A cancelled blow, and the blow of a zombie
  that died in its wind-up, explain nothing. The blow that a zombie can have struck unseen before its death needs its
  wind-up too, so that allowance became smaller.
- **Two more failures of the driver, seen in repeated runs after this repair:**
  - Run `8b2b4d0b`: `the speed of a survivor in a stain was measured`. The player began to walk home about 40 ms before
    the second bloater burst, and that walk could not be stopped. Afterwards the stain was too far away for its 20 s. The
    first stain was closed by a spitter and brutes. Now a burst stops the walk home and the walk to a bow post.
  - Run `f1c68249`: `CAMPAIGN_ARCHETYPE_MISSING spitter`. The spitter comes with the second call of a portal, 30.5 s
    after the first. The preparation of the camp took until 252 s instead of about 239 s, because the last order for the
    left wall came a moment later and the workers from the right wall took it instead of the idle ones in the middle. So
    the second call would have been at 282.6 s, after the last allowed time of 280 s. This happens before the first
    zombie exists and has nothing to do with the fights. The last call may now be at 290 s. The end at 590 s and
    everything that the case must see are unchanged.

## campaign.headless.defeat

- **Failure:** `CAMPAIGN_DEFEAT_LIVES survivor-01 stands after 13 blows`.
- **Cause:** the club of the stand-in pushes a survivor 0.4 u with each hit. The records show the gap 1244 after the
  first hit and 1644 after the second one. The club reaches 1400, so the other eleven blows missed.
- **Kind:** outdated expectation. The driver placed the survivor once and expected it to stay there.
- **Change:** before each blow the survivor walks back when the club does not reach it. The limit of 12 blows for one
  life stays.
- **The same fault in a window case:** `dieByClub` in `campaign-lan.cjs` (`campaign.lan.outcomes` and its form for four
  players) places the survivor once at 900 and allows 12 blows. It got the same repair. It was **not run**, because
  window cases need the desktop.

## Proposed, not changed

- `.planning/phases/08-zombie-campaign-and-outcomes/08-SCENARIOS.md` still says that the last call in
  `campaign.headless.archetypes` is before 280,000. It is 290,000 now.
- No change of the specification, of content files or of pinned documents is needed.

## Review of the repairs

A reviewer read the commits above and found places where a judge was weaker than it should be. The audit got the facts
that were missing. One limit became wider, for a point between two audit rows, and only as far as the hits allow.

- **A cancelled blow kept its landing time.** Fixed.
  - The audit gives each strike `LandsAt` while the blow is in the air and `LandedAt` after it landed. A cancelled blow
    has neither.
  - `blowBook` collects what the records and the audit tell about each blow. `combatSpan` and `chronicle` ask it when
    the fight is read, not when the record comes, because the audit can tell a cancel later than the record of the
    harm.
  - A blow is cancelled when the audit or a record says so, when its zombie staggers or falls before the landing, when
    it begins another attack before the landing, and when it dies before the landing.
  - Without such a fact the planned landing counts. So a blow that the audit does not know yet still explains a loss.
- **`waveWalks` accepted a push of any size.** Fixed. The audit gives each zombie its number of `Hits`. Each new hit
  explains a push of 2 u at most, which is the maximum in the content. A push without a new hit is a failure. The
  pushes before the first audit row of a zombie have the same limit.
- **A point between two audit rows could be refused wrongly.** Fixed. Two hits can push a zombie out and back between
  the rows. The limit is a little tighter than the reviewer proposed. The reviewer divided the whole way of all hits.
  The judge now splits the hits into those that push out and those that push back. So a single hit allows no way out
  and back.
- **Gaps in the tests.** Closed.
  - Three self-tests judge a blow of a brute with a knife that was cancelled, that landed, or whose zombie died. All
    three fail on the code before the repair.
  - `FightAuditTests` lets a spitter strike and then really spit. It also proves the landing times, a cancel, and a
    push that a wall or an end of the world stops.
- **`dieByClub` in `campaign-lan.cjs`.** It reads the place of the stand-in each time. It was not run, because it is a
  window case.
- **The comment at `LastCall`.** Corrected. 290 s, 2 s of delay, up to 10 s of release and a walk of 254 u at 1 u/s
  give 556 s. That is 34 s before the end. The bloaters in three stored runs walked 1.000 u/s.

What stays open:

- The game reads the audit at most each 100 ms. A blow stays in doubt when its zombie is hit in the air and begins its
  next attack after the planned landing, or dies after it, before the audit is read again. A complete record that shows
  the hit closes this doubt. Without one the planned landing counts.
- After the last audit row of a zombie nothing tells of more hits. A public point there gets only the pushes until that
  row, so a push in this gap can still refuse it. The judge is strict there, not weak.
- `helpless` reads only the last hit, and `dieByClub` does not check its walk back. The reviewer asked for no change.
- A second reviewer named a third doubt of one step: a zombie that is killed in the step of its landing, before the
  blows land, counts as if its blow had landed. The comment at `blowBook` says so now.
