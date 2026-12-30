# Quick task 261230-0l7: notes of the core fixes after the review

Only `core/**` and its unit tests changed. The save format is the same and the LAN protocol stays version 10, without a
new field. The specification, the guides, the content, the checksums and `game/foundation/**` were not touched. The
sentences they need are below.

## Findings

| # | Result | Commit | Tests |
| --- | --- | --- | --- |
| 1 | Fixed. At the landing the hand must still hold the item of its `HandStrike.Item` (or still nothing). Otherwise the blow ends as a miss: no hit, no wear, and the stamina and the wait stay. | `0984773b` | `FightHeavyBlowTests`: empty hand to bat, club to bat, machete, another club, arrows and nothing, the same club kept or taken away and back, moved to the other hand, broken, and beside a portal. They replace `Landing_StrikesWithTheHandOfTheMoment`. |
| 2 | Fixed. The strike and the wind-up of a zombie show until the later of the end of its interval and 400 ms after the landing (`FightProjections.FollowMilliseconds`). | `54caceb5` | `FightRowsTests`: brute and bloater with a knife, from the start until after the landing; no overlap; a cancelled blow is gone. |
| 3 | Fixed. `damageFactor` with the strongest melee attack may give at most 10000 damage, and `intervalFactor` with the slowest one at most 600 s. The bow does not count, because it has no heavy blow. | `9a8fe6a7` | `ImpactDefinitionTests.Heavy_BeyondWhatASaveHolds_IsRefused`: at and just above both limits, for a weapon and for the fists. |
| 4 | Fixed. While a player is down, an edit that changes anything outside its own gear is answered `Rejected`. Moves inside its own gear and quick slots still work. It can select a target, but does not reach out for it. | `c8e71450` | `FightDownGearTests` (new). |
| 5 | Core part fixed: `bag` with `Open = true` is answered `Rejected` while the player is down. Closing is still accepted. The client part is open, see below. | `906d3efc` | `FightDownTests.Player_Down_IsToldThatTheBagStaysClosed`. |
| 6 | Fixed. `ZombieShots.Wait` also clears `StrikeAt`, `StrikeAim` and `LandedAt`. | `ce35cb19` | `ZombieAmmunitionTests.Refill_NothingToTake_DoesNotRepeatEachStep`, extended. |
| 7 | Fixed. The force and impact numbers name their limits, and `CampaignTableLimitsTests` has no exception for them any more. | `94cc50f0` | `CampaignTableLimitsTests`. |
| 8 | No defect found, only tests added. | `a46d7cc1` | `FightTwoPlayersTests`, `FightDownJobsTests` (new). |
| 9 | Not a defect on this branch, only tests added. | `fb74457b` | `FightTwoPlayersTests.Hits_InOneStep_ShowTheStrongerEffect` (both orders), `Hits_InTwoSteps_ShowTheLastOne`. |

Details:

- **2.** 400 ms is the follow-through of the fastest unarmed blow (runner: 650 ms interval, 250 ms wind-up), so no
  unarmed blow shows longer than before. A zombie cannot begin a blow while one is in the air
  (`RunHands.Cooling`). When its interval is shorter than its wind-up, the next blow begins in the step of the landing.
  The follow-through is then replaced by the new wind-up at once. That is the present balance and was not changed.
- **4.** `ItemActionStatus.Rejected` is new. A save writes it as `Incompatible`, so no new word enters a save.
- **8.** Two heavy blows in one step land in the order of the survivor IDs, not of the presses. The first throws the
  body, and the second only hurts it if it still reaches it. A bat throws a shambler 2 u away, so a second player
  beside the first one misses.
- **9.** `RunImpact.Noted` already keeps the stronger effect of two hits with the same `At`; it has done so since before
  this branch was cut (`13706c37`). The tests passed without a change of the core. What remains is the case that was
  left as it is: hits in two different steps between two states that a machine receives. There the last one is shown,
  and only `Number` tells that there were two.

## Sentences for the specification, section 17.15

- **Heavy blow**, after "or on a portal, or it misses.": "It lands only with what the hand held at the press. When the
  hand then holds something else, or its weapon broke, the blow is lost; its stamina and its wait stay."
- **Knockdown**, in place of "Items can still be moved in an open inventory.": "The player can still move items inside
  the gear of the survivor, but it takes nothing from the stash, a body, a pile or another survivor, puts nothing there
  and drops nothing until it stands. It cannot open its bag in this time."

A player's guide that describes the fall needs the same two rules.

## Field documentation

In `game/content/schema/fields-items-combat.json` and `docs/content/fields.md` these limits now also depend on another
value (`follows`):

- `/impact/heavy/damageFactor`: "times the highest /attacks/*/damage of a melee attack at most 10000"
- `/impact/heavy/intervalFactor`: "times the highest /attacks/*/intervalSeconds of a melee attack at most 600 seconds"
- `/attacks/*/damage` and `/attacks/*/intervalSeconds` of the melee attacks: the same rule from the other side. With the
  present factor of 1.5 the highest values that load are about 6666.66 damage and 400 seconds.

## Changes that the presentation needs

- **Bag (finding 5).** `RootScene` drops the answer of `SubmitBag`, and `BagOpening` opens the window after 900 ms even
  when the host refused. So the window still opens for a player that is down, while everybody else sees a closed bag.
  `BagOpening` should close when the receipt of its `bag` request is not `Accepted`, or when the own character has a
  `Fall`. The key should not begin an opening while there is a `Fall`.
- **Item text (finding 4).** `InventoryPaneSend.Copy` has no text for `Rejected` and shows "Item does not fit. Rotate it
  or choose another grid." It should show "Knocked down. Wait until you stand."
- **Strikes (finding 2).** `RigHands` and `SoundStrikes` read only the strike and wind-up rows, so they need no edit.
  This was checked by reading, not in the running game.

## Test results

Strict build: 0 warnings, 0 errors. 58 test classes with 1406 tests: 1406 passed, 0 failed, 0 skipped.
The whole suite, `check.cjs` and the
running game were not used.
