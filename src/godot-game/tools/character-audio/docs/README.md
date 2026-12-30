# Character audio generator

This tool makes every sound of a character, the music of the game, and the wind and insects outside. **Everything in its files is computed from code and seeds.** No recording, sample, loop or other third-party material is in them. A few sounds of the donor game were measured as a reference (see [Reference measurements](#reference-measurements)); nothing was copied from them.

## Commands

Run from the checkout root. The tool needs only Node.

```sh
node src/godot-game/tools/character-audio/generate.cjs --write
node src/godot-game/tools/character-audio/generate.cjs --check
node src/godot-game/tools/character-audio/generate.cjs --out <folder>
node --test src/godot-game/tools/character-audio/generate.test.cjs
```

- `--write` writes the generated files into the game. It takes about half a minute; each piece of music has its own thread.
- `--check` renders everything again and fails when a file in the game differs.
- `--out` writes one WAV file to listen to and one picture to look at for each cue and each piece, and changes nothing in the game.
- The self-test renders the effects and the outdoor beds again and compares them. It does not render the music again, because that takes too long for a routine run. For the music it only proves that the stored files have the sizes and hashes in `generated.json` and that they sound as they should.

**After a change to the music code, run `--check` by hand (about 25 s).** No test suite does it. The self-test still passes when the code would now make other music than the stored files hold. The music code is `lib/music/` and what it uses: `lib/math.cjs`, `lib/filters.cjs`, `lib/measure.cjs`, `lib/qoa.cjs`, `lib/resource.cjs` and `lib/documents.cjs`.

The output is deterministic: the same tool gives the same bytes on every machine. That is why the code has its own sine, exponential and random functions in [lib/math.cjs](../lib/math.cjs), and why the self-test refuses `Math.sin` and similar calls. After `--write` changes a file, rebind the content index with the [asset binding tool](../../verification/asset-bindings.cjs).

## What it writes

| File | Content |
| --- | --- |
| `game/assets/audio/character.res` | All effects, mono, 44.1 kHz |
| `game/assets/audio/music-day.res`, `music-night.res`, `music-tension.res` | One piece of music each, stereo, 24 kHz, endless loop |
| `game/assets/audio/ambience-day.res`, `ambience-night.res` | The outdoor beds, stereo, 24 kHz, endless loops of 40 s |
| `game/content/audio/generated.json` | The list of all sounds |

The `.res` files are Godot binary resources that hold `AudioStreamWAV` streams in the QOA format. Double-click one in the editor to listen to it. In `character.res` the sounds are metadata entries; the name is the sample id with `_` instead of `.`. An export takes `.res` files as they are, without an import step and without a change to the export presets.

## The document

`generated.json` has four parts.

- `bank` gives the path, size and SHA-256 of the effects file, and the format, sample rate and channel count of all its samples.
- `cues` lists the effects. A cue is one action, such as `step.wood.run`. Its `samples` are variants of the same sound. Play a random one, but not the same one twice in a row. The work sounds of the camp (`saw.stroke`, `workshop.work`) follow the number of the stroke instead, so every player hears the same one (`SoundTurn`).
- `music` lists the pieces.
- `ambience` lists the outdoor beds, with the fields of a piece but without a key and a bar grid.

| Field | Meaning |
| --- | --- |
| `use` | When the sound plays |
| `gain` | Suggested linear volume, 0 to 1, before the volume settings of the player |
| `pitch` | Suggested random pitch range: 0.06 means a pitch scale between 0.94 and 1.06 |
| `spread` | Suggested random volume range: 0.2 means the gain times 0.8 to 1 |
| `offset`, `length` | Where the QOA stream lies in the file, in bytes. The range starts with the `qoaf` header, so it is the complete `Data` of an `AudioStreamWav` |
| `sha256` | In a sample: the hash of that byte range. In `bank`, `music` and `ambience`: the hash of the whole file |
| `frames` | Length in samples per channel |
| `loopStart`, `loopEnd` | Loop points of a piece or a bed in samples. The samples behind `loopEnd` repeat the start, for players that read ahead |
| `beatsPerMinute`, `beatsPerBar`, `bars` | The bar grid, for a change on a bar line |

## Where the game reads it

[SoundBank](../../../game/foundation/sound/players/SoundBank.cs) reads the document and all six files as plain bytes when the game starts, and checks sizes and hashes. A missing cue or a wrong byte stops the start. [SoundCues](../../../game/foundation/sound/library/SoundCues.cs) names every sound the game plays; a new cue needs an entry there and a rule that plays it. [Sound in the game](../../../game/docs/README.md#sound) describes the rest of the path.

The game relies on these moments inside the samples. Change them together with the code that uses them.

| Sound | Moment | Used by |
| --- | --- | --- |
| `zombie.step` | The foot lands about 0.23 s after the start | `SoundSteps` skips the first 0.15 s |
| `step.*.back` | The toe drags about 0.12 s before the foot lands | `SoundSteps` skips the first 0.06 s |
| `swing.*` | Loudest 0.08 to 0.16 s after the start | `SoundStrikes` meets the drawn contact with it |
| `heavy.*` | Loudest after about 0.16 s (fist), 0.14 s (knife), 0.185 s (machete), 0.27 s (club), 0.235 s (bat) | `SoundStrikes`: loudest at the published landing of the heavy blow |
| `kick.swing` | Loudest about 0.13 s after the start; `kick.hit` begins with the contact | `SoundStrikes` and `SoundWounds`: the kick meets the body 50 ms after the shove |
| `fall.body` | The body lands about 0.07 s after the start | `SoundFalls`: the thud meets the moment in which the drawn body reaches the ground |
| `death.fall` | The body lands about 0.2 s after the start | `SoundStrikes` meets the drawn fall with it |
| `arrow.pass` | Loudest in the middle, at about 0.19 s | `SoundBows` starts it before the arrow is nearest |
| `forage.dig` | The hand meets the soil about 0.045 s after the start, then it pulls until about 0.3 s | `RigMotion` starts it 0.05 s (`DigLeadSeconds`) before the drawn hand is lowest |
| `saw.stroke` | The saw cuts for the first 0.4 s, turns, and comes back lighter; it is over before 0.77 s | The saw picture of the sawmill: one cycle of 0.8 s (`sawCycleMilliseconds` in `buildings.json`), the saw at the top at the start and deepest at the half |

## Sound design

An effect is a small physical model, not a filtered noise burst. A footstep is a heel, a sole and the ground: soil and leaves crunch in hundreds of tiny ticks, boards and plates ring in their own modes. Each kind of ground of the map has its own step: trodden earth (`ground`), meadow grass (`grass`) that brushes the shoe, the dry leaves and twigs of the forest floor (`leaves`), gravel (`gravel`) whose pebbles knock and grind, wet mud (`mud`) that closes around the foot, and ash (`ash`) that gives a muffled puff. The [ground art generator](../../ground-art/docs/README.md) names the same surfaces in the `step` field of each kind. Breath and voices pass through a throat with moving resonances. Zombies have vocal folds that close unevenly and fluid in the airway.

- **Left and right.** A swing of the right hand is short and bright, with its peak late. A swing of the left hand is longer and lower, peaks early and carries more cloth.
- **Heavy blow.** `heavy.*` is the swing of the same weapon with the whole body: longer, lower and louder, with a dark breath just before the fastest moment. The game needs no `effort.strike` beside it.
- **Shove and fall.** `kick.hit` is a sole on clothes: deep, without a crack. `fall.body` is a living body with its gear, shorter than `death.fall`, and holds no voice. `effort.rise` (a person) and `zombie.rise` end within the 0.6 s of getting up.
- **Blood.** `blood.splat` plays with most blows, so it is about 15 dB below a hit and holds no hiss.
- **Bow.** `bow.draw` reaches full draw after 0.8 s and may be stopped at any moment with a fade of about 30 ms.
- **Timing.** Most sounds begin with the contact. These do not: a backward step (`step.*.back`) drags for about 0.12 s before the contact, a `zombie.step` for about 0.23 s; the hand closes in `equip.weapon` after about 0.17 s; `arrow.pass` is loudest in the middle.
- **Loudness.** All variants of a cue have the same loudness, measured over their loudest tenth of a second. The level between cues comes from `gain`.
- **Camp.** `camp.bell` is one cast bell in every variant: the tones of a bell (hum, prime, minor third, fifth, octave), three blows, and a ring of three seconds. `saw.stroke` and `workshop.work` repeat for as long as the work lasts, so they are quiet, hold little hiss, and swell and end softly. The saw has five variants, because it moves every 0.8 s all day; an odd number of variants lets `SoundTurn` use each of them once in every round. `forage.dig` is a hand in soil: it has no knock.

The three pieces share the notes of D minor and F major, so a cross-fade between them never clashes. `music.day` and `music.night` are sparse felt piano, plucked strings and slow string chords. `music.tension` holds a low D under half-step tensions, with a soft heartbeat drum.

The two outdoor beds are quieter than the music. By day the wind swells and the leaves answer each gust; by night four crickets sing in bouts over a far chorus of insects and a distant wind. Every movement in a bed fits its loop a whole number of times, so it repeats without a seam. The game cross-fades the beds at nightfall and at dawn.

`zombie.burst` is the wet end of an acid bloater. It is only a sound: the stain that stays harms nobody.

## Tool layout

| Module | Purpose |
| --- | --- |
| [generate.cjs](../generate.cjs) | Command line, previews |
| [lib/math.cjs](../lib/math.cjs), [lib/filters.cjs](../lib/filters.cjs) | Repeatable math, named random series, filters |
| [lib/synth.cjs](../lib/synth.cjs) | Building blocks of the effects: ringing bodies, grit, creaks, bubbles, rushing air, thumps, the final level |
| [lib/throat.cjs](../lib/throat.cjs) | Breath and voice |
| [lib/effects](../lib/effects/index.cjs) | The cues: `steps`, `body`, `melee`, `bow`, `hands`, `undead`, `camp` |
| [lib/music/score.cjs](../lib/music/score.cjs) | The pieces, note by note |
| [lib/music/instruments.cjs](../lib/music/instruments.cjs), [room.cjs](../lib/music/room.cjs), [render.cjs](../lib/music/render.cjs) | Instruments, the hall, and the performance with its balance |
| [lib/ambience.cjs](../lib/ambience.cjs) | The outdoor beds: wind, leaves and insects |
| [lib/qoa.cjs](../lib/qoa.cjs), [lib/resource.cjs](../lib/resource.cjs), [lib/wav.cjs](../lib/wav.cjs) | File formats |
| [lib/measure.cjs](../lib/measure.cjs), [lib/picture.cjs](../lib/picture.cjs) | Loudness, spectrum, pictures |
| [lib/documents.cjs](../lib/documents.cjs) | The game files and the document |

To change a sound, edit its function, run `--out`, listen, then run `--write`. The random series of a variant has the name of that variant, so a change to one cue leaves the others as they are.

## Reference measurements

These donor sounds gave the first targets for length, attack and brightness. Loudness is that of the loudest tenth of a second; the center is the balance point of the spectrum.

| Donor sound | Length | Peak | RMS | Loudness | Center | Attack |
| --- | --- | --- | --- | --- | --- | --- |
| Running step 3294 | 0.25 s | -9.7 dB | -31.8 dB | -28.2 LUFS | 1762 Hz | 1.9 ms |
| Running step 4949 | 0.25 s | -9.1 dB | -31.4 dB | -28.0 LUFS | 1442 Hz | 1.8 ms |
| Swing 3369 | 0.44 s | -3.5 dB | -25.4 dB | -17.9 LUFS | 2454 Hz | 18.5 ms |
| Swing 4872 | 0.40 s | -3.6 dB | -24.3 dB | -16.9 LUFS | 3297 Hz | 28.7 ms |
| Body hit 2880 | 0.34 s | -2.5 dB | -19.2 dB | -14.5 LUFS | 1262 Hz | not measured |
| Body hit 3700 | 0.27 s | -2.5 dB | -19.9 dB | -15.4 LUFS | 1815 Hz | not measured |
| Bow shot 3288 | 0.07 s | -3.1 dB | -23.3 dB | -24.9 LUFS | 929 Hz | 2.0 ms |
| Arrow in ground 3640 | 0.10 s | -3.1 dB | -18.9 dB | -20.6 LUFS | 136 Hz | 6.1 ms |
| Arrow in wall 4434 | 0.14 s | -3.1 dB | -24.8 dB | -20.4 LUFS | 3825 Hz | 0.9 ms |
| Zombie 3150 | 0.50 s | -4.0 dB | -24.7 dB | -18.5 LUFS | 2996 Hz | not measured |
