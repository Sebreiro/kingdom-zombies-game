# Sounds that play when the game quits: measurement

Evidence for the entry [Sounds that play when the game quits](../../../docs/workflow/engine-defects.md#sounds-that-play-when-the-game-quits). Measured on 2026-12-25 for finding R1-L20-05, because the first measurement had left no record.

## Setup

- Engine: Godot 4.7.2 .NET (`4.7.2.stable.mono.official.ed1daf0bf`), Windows 10, `--headless`. No window opens, and the audio driver is `Dummy`.
- The project holds the four files below and nothing of the game. It lay in a scratch folder, which is deleted.
- Each form of the scene ran 20 times in a process of its own. A run counts the lines `Leaked instance` of `--verbose` and reads the warning.

One run:

```text
Godot_v4.7.2-stable_mono_win64_console.exe --headless --verbose --path <project> -- playing 3 0
```

All runs:

```text
node series.cjs <engine> <project> <empty folder for the user data>
```

## Result

Three sounds play in every form, unless the row says something else. Every run ended with code 0.

| Form | Meaning | Runs with leaked objects | Leaked objects in such a run |
| --- | --- | --- | --- |
| `playing 3 0` | Quits while the sounds play | 13 of 20 | 6 |
| `leaving 3 0` | Stops the players in `_exit_tree` | 10 of 20 | 6 |
| `waiting 3 1` | Stops them 1 frame (7 ms) before it quits | 11 of 20 | 6 |
| `waiting 3 5` | 5 frames (34 ms) | 6 of 20 | 6 |
| `waiting 3 10` | 10 frames (69 ms) | 0 of 20 | |
| `waiting 3 30` | 30 frames (207 ms) | 0 of 20 | |
| `mixing 3 1` | Stops them, waits until the next audio step has begun and one frame more (14 to 104 ms) | 0 of 20 | |
| `mixing 3 2` | The same with two audio steps | 0 of 20 | |
| `playing 4 0` | Quits while four sounds play | 20 of 20 | 8 |
| `playing 0 0` | No sound plays | 0 of 20 | |

- A run leaks either every sound or none. Each leaked sound is one `AudioStreamPlaybackWAV` and one `AudioStreamWAV`.
- The cause is the audio step. After a stop and one audio step nothing leaked: 60 more runs of `mixing 3 1` gave 0 of 60 as well, also when the step came after only 14 ms. After 34 ms without that condition 6 of 20 runs leaked.
- Without a wait it is chance: sometimes an audio step still comes while the engine ends.

An earlier series of the same day, before the form `mixing` existed, gave the same picture: `playing 3 0` 15 of 20, `leaving 3 0` 17, `waiting 3 0` 10, `waiting 3 1` 9, `waiting 3 2` 14, `waiting 3 5` 6, `waiting 3 10` 0, `waiting 3 30` 0, `playing 4 0` 19, `playing 0 0` 0.

**Difference from the first measurement.** The entry said 6 objects in 6 of 6 runs for the first two forms. That is too certain: about half to three quarters of the runs leak. The number of objects, the cause and the result of 30 frames are confirmed.

## Output of the series

```text
playing 3 0 (0 to 0 ms)
  13 of 20: exit 0, Dummy, 3 play, warning 6, 3 playbacks and 3 streams of 6
  7 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
leaving 3 0 (0 to 0 ms)
  10 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
  10 of 20: exit 0, Dummy, 3 play, warning 6, 3 playbacks and 3 streams of 6
waiting 3 1 (6.8 to 6.9 ms)
  11 of 20: exit 0, Dummy, 3 play, warning 6, 3 playbacks and 3 streams of 6
  9 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
waiting 3 5 (34.4 to 34.5 ms)
  14 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
  6 of 20: exit 0, Dummy, 3 play, warning 6, 3 playbacks and 3 streams of 6
waiting 3 10 (69 to 69 ms)
  20 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
waiting 3 30 (207 to 207 ms)
  20 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
mixing 3 1 (13.8 to 103.5 ms)
  20 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
mixing 3 2 (103.5 to 193.2 ms)
  20 of 20: exit 0, Dummy, 3 play, warning none, 0 playbacks and 0 streams of 0
playing 4 0 (0 to 0 ms)
  20 of 20: exit 0, Dummy, 4 play, warning 8, 4 playbacks and 4 streams of 8
playing 0 0 (0 to 0 ms)
  20 of 20: exit 0, Dummy, 0 play, warning none, 0 playbacks and 0 streams of 0
```

## Files of the project

`project.godot`:

```ini
config_version=5

[application]

config/name="Sound exit"
run/main_scene="res://main.tscn"
```

`main.tscn`:

```ini
[gd_scene load_steps=2 format=3]

[ext_resource type="Script" path="res://main.gd" id="1"]

[node name="Main" type="Node"]
script = ExtResource("1")
```

`main.gd`:

```gdscript
extends Node

# Arguments after "--": the mode, how many sounds play, and how many frames or audio steps pass between the stop
# and the quit.
#   playing  quits while the sounds play
#   leaving  stops the players in _exit_tree
#   waiting  stops the players, waits the frames and quits
#   mixing   stops the players, waits until the engine began so many audio steps, waits one frame and quits
var mode := "playing"
var wait := 30
var players: Array[AudioStreamPlayer] = []


func _ready() -> void:
	var arguments := OS.get_cmdline_user_args()
	mode = arguments[0]
	wait = int(arguments[2])
	for index in int(arguments[1]):
		players.append(player(index))
	run()


# One second of a quiet tone. Each player has a stream of its own, as different sounds of the game have.
func player(index: int) -> AudioStreamPlayer:
	var data := PackedByteArray()
	data.resize(44_100 * 2)
	for sample in 44_100:
		data.encode_s16(sample * 2, int(3_000 * sin(sample * TAU * (220 + 110 * index) / 44_100)))
	var stream := AudioStreamWAV.new()
	stream.format = AudioStreamWAV.FORMAT_16_BITS
	stream.mix_rate = 44_100
	stream.data = data
	var node := AudioStreamPlayer.new()
	node.stream = stream
	add_child(node)
	return node


func stop() -> void:
	for node in players:
		node.stop()


func run() -> void:
	for node in players:
		node.play()
	for frame in 20:
		await get_tree().process_frame
	var heard := players.filter(func(node: AudioStreamPlayer) -> bool: return node.playing).size()
	var from := Time.get_ticks_usec()
	if mode == "waiting":
		stop()
		for frame in wait:
			await get_tree().process_frame
	if mode == "mixing":
		stop()
		for step in wait:
			await audio_step()
		await get_tree().process_frame
	print("SOUND_EXIT mode=%s playing=%d driver=%s display=%s waited_ms=%.1f" % [mode, heard,
			AudioServer.get_driver_name(), DisplayServer.get_name(), (Time.get_ticks_usec() - from) / 1000.0])
	get_tree().quit()


# The time since the last audio step falls when the next one begins.
func audio_step() -> void:
	var last := AudioServer.get_time_since_last_mix()
	while true:
		await get_tree().process_frame
		var now := AudioServer.get_time_since_last_mix()
		if now < last:
			return
		last = now


func _exit_tree() -> void:
	if mode == "leaving":
		stop()
```

`series.cjs`:

```js
// Runs every form of the scene twenty times. Arguments: the engine, the folder of the project, an empty folder for the user data.
const {spawnSync} = require('node:child_process');
const [engine, project, appdata] = process.argv.slice(2);
const forms = ['playing 3 0', 'leaving 3 0', 'waiting 3 1', 'waiting 3 5', 'waiting 3 10', 'waiting 3 30', 'mixing 3 1',
  'mixing 3 2', 'playing 4 0', 'playing 0 0'];
for (const form of forms) {
  const seen = {}, waited = [];
  for (let run = 0; run < 20; run++) {
    const {status, stdout, stderr} = spawnSync(engine, ['--headless', '--verbose', '--path', project, '--', ...form.split(' ')],
      {encoding: 'utf8', windowsHide: true, timeout: 30_000, env: {...process.env, APPDATA: appdata}});
    const text = stdout + stderr;
    const [, playing, driver, ms] = /SOUND_EXIT .*playing=(\d+) driver=(\w+) .*waited_ms=([\d.]+)/.exec(text);
    const leaked = [...text.matchAll(/Leaked instance: (\w+):/g)].map(([, type]) => type);
    const of = type => leaked.filter(name => name === type).length;
    const key = `exit ${status}, ${driver}, ${playing} play, warning ${/WARNING: (\d+) ObjectDB/.exec(text)?.[1] ?? 'none'}, `
      + `${of('AudioStreamPlaybackWAV')} playbacks and ${of('AudioStreamWAV')} streams of ${leaked.length}`;
    seen[key] = (seen[key] ?? 0) + 1;
    waited.push(Number(ms));
  }
  console.log(`${form} (${Math.min(...waited)} to ${Math.max(...waited)} ms)\n`
    + Object.entries(seen).map(([key, count]) => `  ${count} of 20: ${key}`).join('\n'));
}
```
