# Quick task 261230-0l7: notes of the sound step for the step that plays the cues

Step 8a added 16 cues with 60 variants from the generator (commit `970274cc`). Nobody has heard them; the figures
are measured. "Peak" is the time in milliseconds from the start of the sound to its loudest moment.

| Cue | Variants | Length s | Peak ms | Rank |
| --- | --- | --- | --- | --- |
| `heavy.<fist, knife, machete, club, bat>.<right, left>` | 3 each | 0.29 to 0.55 | 160, 140, 185, 270, 235 | 3 |
| `kick.swing` | 4 | 0.23 | 130 | 3 |
| `kick.hit` | 5 | 0.20 | at the contact | 4 |
| `fall.body` | 5 | 0.36 to 0.41 | 70 | 3 |
| `effort.rise` | 5 | 0.40 to 0.48 | none | 2 |
| `zombie.rise` | 5 | 0.53 to 0.64 | none | 2 |
| `blood.splat` | 6 | 0.14 to 0.20 | at the contact | 0 |

What the playing step has to do:

- `SoundStrikes.Peak`: add the values of the heavy swings and of the kick.
- `SoundHands`: add the contact of a heavy blow (it lands 400 ms after the press) and of the kick.
- Start `fall.body` 70 ms before the drawn body meets the ground.
- `SoundWear.Armor`: answer `plate` for the helmet IT-18 (it answers `light` now), so a blow on a helmet clanks. No
  helmet cue was added, because the helmet is drawn as a metal shell.
- A heavy swing has the breath of the effort in it: do not add `effort.strike` to it.
- `blood.splat`: at most two at once and half the hearing distance; the own survivor's splat still gets its rank
  bonus.
- Direct runs of the sound unit tests need `KZ_PROOF_ROOT` set to the worktree.
- The files for listening are in the main checkout under `.local/builds/261230-0l7-living-fights-sounds/`.

## Step 8b: what plays when

The code is in `game/foundation/sound/characters`: `SoundStrikes` (swings, voices, kick swing, cancel), `SoundWounds` (hits,
blood, cries, deaths), `SoundFalls` (thud and rise), `SoundWalls` (hits on walls and portals), and `SoundHands` with
`SoundLanding` (when which blow lands). The only change outside the sound folder is one line in `RootScene`: it hands
`Fight.Blood` to `GameSound.Blood`.

| Cue | Trigger | Moment |
| --- | --- | --- |
| `zombie.attack`, `spit.gather` (bloater) | a new `WindUp` of a zombie | at the start of the wind-up |
| `swing.*` of a zombie | its `WindUp` | loudest at `LandsAt`; the second weapon 140 ms later |
| `heavy.<weapon>.<hand>` | the `WindUp` of a player | loudest at `LandsAt`; no `effort.strike` |
| `swing.*`, `effort.strike` of a person | a new `StrikeAt` that is not heavy | as before, contact 50 ms after the strike |
| `hit.flesh.*`, `zombie.claw`, `hit.armor.*`, `hit.cloth` | a new `Hit.Number` (or a death) | at the drawn contact: the landing of a blow with a wind-up, 50 ms after a light strike |
| `hit.wall.*` | a structure or portal lost health and a blow landed there | the same; a blow in the air or a cancelled one never counts |
| `kick.swing` | a new `ShoveAt` | loudest 130 to 146 ms after the shove |
| `kick.hit` | a new `Hit` of the kind `kick` | 50 ms after the shove (corrected in step 7b), `contact_kick` of the rig; no blood, no cry |
| `fall.body` | a new `Fall` | the thud (70 ms after its start) when the body meets the ground, see below |
| `effort.rise`, `zombie.rise` | `Fall` | 600 ms before `Fall.Until` |
| `blood.splat` | each hit that takes health, also an arrow, a spit and a death | with the first contact; nothing while the blood switch is off |

The body meets the ground this long after the fall begins, measured on the clips of the generator (all eight bodies are
within 20 ms): `fall_back_a` 370, `fall_back_b` 300 (hip), `fall_back_c` 260 (seat), `fall_front_a` 290 (knees and hands),
`fall_front_b` 350.

### For the merge with the rig runtime

- **`GameSound.FallClip` is connected since step 7b.** The rig runtime chooses the variant of a fall. Set this property to a function
  that gives the clip name of a character, for example `fall_back_b`. Until then the thud uses 315 ms, up to 55 ms
  away from the drawn contact.
- The kick must be drawn from its start at `ShoveAt`, so that the foot lands 50 ms later (it was 140 ms before the effects step, see "Step 8b" and U-17). If the rig starts it later in
  the clip, change `SoundHands.KickMilliseconds`; the swing follows.
- The lines "No rule yet" in `tools/character-audio/docs/README.md` and the sentence about `SoundHands` in
  `game/docs/README.md` are out of date. Both files were outside this step.

### Decisions

- Swings of a wind-up, thuds and rises follow the run time in each frame and not a delay, so they wait when the run stands
  still. The part of a sound that is late in a frame is left out, so its loudest moment stays exact.
- A cancelled swing that already sounds fades in 30 ms. The voice of the zombie stays: it belongs to the beginning.
- A blow that was first heard of after its landing has no swing.
- The attacker must fit the hit: landing time (up to 100 ms before the hit, one step of the host), heavy or not, and the
  kind of its weapon; then the side and the distance decide. If nobody fits (the attacker died, or the weapon broke), the
  hit alone chooses the sound, and a swing is then blunt.
- Hits of several attackers on one body in one frame sound like one, the best fitting one.
- One shove that hits several bodies asks for `kick.hit` on each, but the rule for equal sounds in 28 ms lets only the
  loudest through, as for every other sound.
- The hit of a heavy blow is 1.2 times as loud.
- The helmet clanks also over light armour, in the same third of the blows as before.

### Tests

- New: `FightSoundTests`.
- `CampaignSoundTests.Blow_OfARealZombie_IsHeardOnTheWall`: goes on until the last blow has landed.
- `SoundStage.Person` has `landsAt` for a zombie, which gives it a wind-up. A zombie without one is cancelled now, so these use
  it: `CharacterSoundTests` Blow_OnAWall (contact at the landing instead of 50 ms after the strike), Wall_WithoutABlow,
  Wall_AfterAWoundThatAnotherHides, Wall_AfterAWoundThatAGuestMissed, Blow_AtTheTimeOfAWoundElsewhere,
  Blow_OnAStructureWithoutBoards, Blow_BetweenTwoLosses, Blow_AtNothing, Blows_OfACrowd, Blows_OfTheLargestCrowd,
  Hit_OnAWearer, Bloater_AttackAndDeath, Frames_AfterABreak, and `SoundMixTests` Voices_InAFight.
- Bloater_AttackAndDeath and Spit_AtASurvivor also expect `blood.splat`.

### What nobody has heard

Nobody has heard any of this in the game. The tests prove when each sound starts, with the peak times of the table above.
They do not decode the files: single variants may peak up to 45 ms from the table (the limit of the generator test), and
the random pitch of 6 % moves a heavy swing by up to 16 ms. How loud blood, kick, thud and heavy hits are beside each
other, and how a faded swing sounds, needs ears.
