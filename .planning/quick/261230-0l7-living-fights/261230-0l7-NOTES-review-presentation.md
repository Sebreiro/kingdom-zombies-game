# Quick task 261230-0l7: notes of the presentation fixes after the review

A fresh reviewer named nine defects of the drawn and heard fight. I read the code of each one first: all nine are real,
and all nine are fixed. Paths are relative to `src/godot-game/`. The core, the content and the checksums are unchanged.

## The findings

| Number | Commit | What changed |
| --- | --- | --- |
| 1 | `f6bb1973` | `RigReaction` remembers the last hit that made the actor stagger. A weaker hit does not end the stumble; its own end, a newer stumble or a fall does. It is also forgotten when the host publishes no hit, so a restored run shows no old stumble. |
| 2 | `1044896d` | `BodyPush` goes on with an unfinished way when the newest hit has no push. Only a hit with a push starts a new way. The early return for a crowd without ways is the same. |
| 3 | `d864327d` | `FightHits` remembers the characters of the first state it sees. Their hit counter is unknown, so their first hit counts once. A character that comes later still counts from 0. |
| 4 | `60568a5e` | The new `StainKeys` makes the names of the weapons and fists only when the actor or an item changes. `StainMemory.Fade` drops faded stains in each frame. The guard is now in `RigStains`: it does nothing when no stain is remembered and the figure showed none, so the last picture is still cleaned. |
| 5 | `039c7f44` | `CrowdBudget.Always` exempts a hit for `RigReaction.Length`: 300 ms, or the length of the stumble. A fall is exempt while it is published, as before. |
| 6 | `4196f260` | `SoundWounds` asks `FightStriker.Find` for the attacker. When no blow of that attacker fits the kind of the hit, the hit sounds by its kind alone, as before. The sound code already used `FightPlaces`, so the reference is not a new layer. |
| 7 | `9b9f9c1e` | `StainPaint` keeps "nothing written" as null, so the first stain after `Clear` or a change of pieces is always written. |
| 8 | `a63c0d44` | The new `CameraKick.Start` limits the wait of a kick to 50 ms, the time between two states of a large world on a guest. |
| 9 | `b736655e` | `RootScene.Reset` sets `FallClip` back to its default. It is not in `GameSound.Reset`, because the fight page of the hub resets its sound and keeps its appearance. |

## Tests

New cases, each seen red on the old code:

- `RigReactionTests.Stagger_ThenAWeakHit_GoesOn` (2 rows)
- `BodyPushTests.Push_ThenAHitWithoutOne_GoesOn`
- `FightHitsTests.FirstHit_OfABodyFromBeforeTheJoin_CountsOnce` (2 rows; the row of a body that comes later was green)
- `FightSoundTests.Attacker_OfTheSound_IsThatOfThePicture` (2 rows; the row with both in reach was green)
- `CrowdBudgetTests.Turns_Always_IgnoreTheLimit`: a new block for the reactions

New cases without a red run:

- `RigReactionTests.Stagger_ThenAFall_DoesNotComeBack` was green before; it guards the new memory.
- `StainMemoryTests.Fade_StainsThatAreOver_LeaveTheMemory`, `StainMemoryTests.Keys_OfCleanBodies_CostNothing` and
  `FightShockTests.Start_AfterAStall_IsWithinOneFrame` call methods that did not exist before.

Changed cases:

- `FightHitsTests.BothHands_ThatHit_ShowOneAfterTheOther`: the zombie now comes after the first state. In the first
  state its counter would be unknown, and two hits would count as one.
- `FightRowsTests`, the row of a hit in the priority of the crowd: a stumble without a push lasts 420 ms, so it is
  checked at 400 ms, and at 900 ms the zombie no longer has the priority.

Results: the strict build ends with 0 warnings and 0 errors, and 734 tests in 36 classes passed, none failed. The build
and the tests ran on the state with all nine fixes, not after each commit.

| Classes | Tests |
| --- | --- |
| `RigReactionTests`, `BodyPushTests`, `FightHitsTests`, `StainMemoryTests` | 17, 6, 13, 6 |
| `CrowdBudgetTests`, `FightRowsTests`, `FightSoundTests`, `FightShockTests` | 28, 41, 49, 7 |
| `FightPlacesTests`, `CharacterSoundTests`, `CampaignSoundTests`, `RigTumbleTests`, `RigMotionTests` | 15, 102, 22, 9, 25 |
| `AppearanceCastTests`, `CrowdStepsTests`, `PictureSettingsTests`, `FightViewTests` | 6, 8, 6, 50 |
| `RigFightTests`, `RigLegsTests`, `RigBowTests`, `RigWindUpTests`, `RigWoundTests` | 37, 25, 13, 11, 9 |
| `AppearanceTimelineTests`, `AppearanceStateTests`, `DeathBlowTests`, `FarCrowdTests`, `RagdollTests` | 25, 14, 8, 18, 18 |
| `FightLedgerTests`, `FightHubTests`, `FightFixtureTests`, `FightNumbersTests` | 14, 26, 5, 17 |
| `CampSoundTests`, `CampArcherTests`, `BowSoundTests`, `SoundMixTests`, `ArchitectureRuleTests` | 16, 6, 26, 20, 16 |

No unit test covers `RigStains`, `StainPaint` (7) and `RootScene` (9), because they need the engine. The parts of 4 with
rules are in `StainKeys` and `StainMemory`, which are tested.

## What stays

- On the host the counters of the first state really are 0, but `FightHits` cannot tell a host from a guest. When both
  hands hit a body of the first state in one interval, and it is the first hit on that body, one hand shows.
- When a weak hit follows a stagger, `CrowdBudget` sees only the weak hit. In a crowd of more than 60 figures the rest
  of that stumble can move in every second or third frame.
- When a stagger and a weaker hit come between two states, only the last one is published, so no stumble shows.

## To look at in the running game

1. A bat staggers a shambler and an arrow or a knife hits it at once: the stumble goes on and the body slides on.
2. Blood that fades away completely: the last spots go, and clothes changed after that are clean.
3. The hub page of the fights: a new start of a situation shows clean figures.
4. A weapon that was stained, then clean, then stained weakly: only a little blood shows.
5. A fight of more than 60 figures: hit bodies move smoothly after their reaction.
