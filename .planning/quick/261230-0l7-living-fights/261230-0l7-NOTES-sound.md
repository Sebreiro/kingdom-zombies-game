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
