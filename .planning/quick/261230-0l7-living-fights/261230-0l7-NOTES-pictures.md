# Living fights: pictures of the running game

Step 10 of quick task 261230-0l7. Every picture was made with the real game or the real inspection hub in a window
outside the desktop, and looked at by the agent. The pictures are in `.local/temp/fight-pictures/` of the worktree
(not in Git).

## How to repeat it

1. Copy `core`, `game`, `multiplayer-abstractions` and `tools/code-rules` of `src/godot-game` to a scratch folder below
   `.local/temp`. Build the copy without analyzers and run Godot once with `--headless --import` on it. Never change
   the worktree for a picture.
2. In the copy only: replace each `Time.GetTicksMsec()` and `Time.GetTicksUsec()` below `foundation` and in
   `inspection/fight/FightStage.cs` by a clock that runs `KZ_SLOW` times as fast, and set `Engine.time_scale` to the
   same number in `_initialize` of the capture script. Reading a 3840x2160 picture back takes about 90 ms, so at real
   speed the game skips frames. With 0.2 a picture comes every 10 to 15 ms of the game.
3. In the copy only: give `FightFixture` one more mode that reads the kinds, distances, health, stamina and equipment
   from an environment variable. The stock modes are `fight-brute`, `fight-group` and `fight-club`.
4. In `override.cfg` of the copy set `window/size/no_focus=true`. Start the non-console Godot binary with
   `--audio-driver Dummy --position -6000,-3000 --resolution 3840x2160 -s capture.gd`.
5. For a fixture the game needs a run root with the files `observation.owner` (a nonce), `solo/fixture.request` (the
   mode) and `solo/profiles/profiles.json`, and the variables `KZ_LAN_NONCE`, `KZ_FIXTURE_OWNER`, `KZ_LAN_OUTPUT`,
   `KZ_LAN_RUN_ROOT`, `KZ_LAN_ROLE=solo`, `KZ_LAN_INPUT_DRIVER=synthetic-native-ParseInputEvent` and
   `KZ_PROFILE_ROOT`. `solo/profiles/picture.json` sets the two switches of the Picture page.
6. The script loads `foundation/Foundation.tscn`, emits `pressed` of `Menu/Start`, waits for `World`, sends keys and
   mouse buttons with `Input.parse_input_event`, and cuts a region out of the viewport after `frame_post_draw`. For the
   hub it loads `inspection/Inspection.tscn`, picks `world.fights` and each situation, and reads the `time` metadata.

Zombies of the fight fixtures stand still by design, so a limping walk shows only in the hub.

## Found and fixed

| Flaw | Fix | Picture |
| --- | --- | --- |
| The dust of a blow on clothes and improvised armour was one glowing ball that stayed in the air | `baf0b094`: thin puffs of different sizes that go their own ways | before: `hub-situations-2` (shove row), after: `dust-improvised-armor-after-fix` |
| Both feet of a hurt survivor were above the ground for one or two frames when a blow started | `b79b9be7`: the bend goes three times as fast when an act starts, with a test | `feet-before-fix-healthy-hurt-hurtfist`, `feet-after-fix` |
| On the page `world.fights` the picture and the status line covered the frame of the hub | `21d3b6fa`: both stay inside the frame | before: `hub-situations-2` to `-5` (made before the fix), after: `hub-page-after-fix` |
| The camera kick of a shove sank the world, and a pale line of sky showed between hills and ground | `3a830451`: a kick lifts the world or moves it sideways and never sinks it, with a test | `sky-line-before-fix`, after: `shove-three-bodies` |

## Looked at and good

- Wind-ups of shambler, runner and brute, and in the hub of all seven kinds. The one of the runner is short but clear.
- A miss, a knife, a fist, a bat, a machete and an axe; a heavy blow with a bat; a shove of three bodies without blood.
- A fall and a rise of all seven kinds, and of the survivor backwards and forwards. Bodies lie on the ground line.
- Blood in the air, on the ground, on bodies and weapons; the drops are gone after about 26 s. Both switches off: no
  blood and no move of the picture.
- After a kick the strip of ground was equal to the one before the blow in every byte.
- Sparks on plate and helmet. The held side of a hurt survivor. The dragged leg of a hurt zombie (hub).
- The tiles and notices for heavy, wait, staggered and down, and the Picture page.
- All 29 situations of the hub. The same situation played again starts clean.

## Still open

- A hurt survivor at rest stands less than one screen pixel (at 1280x720) above the ground. Seen only when enlarged.
- The column of controls of the hub pages scrolls over the lower frame. The shell of the hub sets its height for every
  page, so this is not a matter of the fight page.
- Not seen in a picture: the notice "Not enough stamina to attack.", the Picture page of the menu in a run, a heavy
  blow of the left hand in the game, and the game of a second player.
