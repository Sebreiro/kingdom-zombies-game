# Quick task 261230-0l7: notes of the rig step for the runtime step

These notes tell the runtime step what the rigs `ch01` to `ch08` offer for fights and how to drive it. They were checked
against `content/animation/locomotion-melee.json` and the scenes in `assets/characters/rig/` after the repairs. All eight
bodies have the same clips, lengths, inputs and facts. The generator documentation is
`src/godot-game/tools/character-rig/docs/README.md`.

## Clips

| Clip | Length in seconds | Where it plays |
| --- | --- | --- |
| `heavy_right_punch`, `heavy_right_thrust`, `heavy_right_swing`, `heavy_left_punch`, `heavy_left_thrust`, `heavy_left_swing` | 1.2 | `Full` standing, `Act` moving |
| `kick` | 0.7 | `Full` only |
| `stagger_a`, `stagger_b` | 0.75 | `Full` standing, `Act` moving |
| `fall_back_a`, `fall_back_b`, `fall_back_c`, `fall_front_a`, `fall_front_b` | 0.8 | `Full` only |
| `rise_back_a`, `rise_back_b`, `rise_front_a`, `rise_front_b` | 0.6 | `Full` only |
| `limp` | 1, loop | `Limp`, over the gaits |
| `press_right`, `press_left` | 0.1, one pose | `PressRight`, `PressLeft` |
| `hit_head`, `hit_fold`, `hit_turn`, `hit_back` | 0.1, one additive pose | `HitHead`, `HitFold`, `HitTurn`, `HitBack` |
| `hurt` | 0.1, one additive pose | `Hurt` |
| `windup` | 0.1, one additive pose | `Windup` |

The library lists the groups under `fight`: `heavy`, `kick`, `stagger`, `fallBack`, `fallFront`, `riseBack`, `riseFront`.
None of these clips except `limp` loops. None of them moves the rig root: the game moves the body.

## Published facts

Scene metadata sits on the rig root. The library has the same values under `timing`.

| Scene metadata | Library key | Value | Meaning |
| --- | --- | --- | --- |
| `windup_heavy` | `heavySeconds.held` | 0.2, 0.32 | Seconds in which the wind-up of a heavy blow is held |
| `contact_heavy` | `heavySeconds.contact` | 0.4 | Second in which a heavy blow lands, for every hand and style |
| `windup_kick` | `kickSeconds.chamber` | 0.07 | Second in which the knee is highest |
| `contact_kick` | `kickSeconds.contact` | 0.14 | Second in which the kick lands |
| `windup_punch`, `windup_thrust`, `windup_swing` | `strikeDrawnFraction` | 0.09, 0.08, 0.09 | Fraction of a strike clip in which the arm is drawn back farthest |
| `contact_punch`, `contact_thrust`, `contact_swing` | `contactFraction` | 0.18, 0.18, 0.21 | Fraction of a strike clip in which the blow lands |
| `contact_second` | `contactFraction.second` | 0.49 | The same for the second hand of `strike_both_*` |
| none | `flinchSeconds` | from 0.02, peak 0.07, until 0.3 | The envelope of a hit reaction |
| `length_<clip>` | `clips.<clip>.seconds` | see above | Length of each clip |

## Tree inputs

All paths are on the `AnimationTree` and start with `parameters/`. The tree runs in manual mode: write the seeks each
frame, then advance it.

| Path | Values | How to drive it |
| --- | --- | --- |
| `parameters/Full/transition_request` | clip name | Heavy blow, kick, stagger, fall, rise and strike of a body that stands |
| `parameters/FullSeek/seek_request` | seconds in the clip | Every frame while `FullMix` is above 0 |
| `parameters/FullMix/blend_amount` | 0 to 1 | 1 while the clip plays, fade at its ends |
| `parameters/Act/transition_request` | clip name | Heavy blow, stagger and strike of a body that moves: the legs go on |
| `parameters/ActSeek/seek_request` | seconds in the clip | As `FullSeek` |
| `parameters/UpperMix/blend_amount` | 0 to 1 | As `FullMix` |
| `parameters/Loco/transition_request` | `move` for the limp | `Limp` lies over the forward gaits only, not over `back` |
| `parameters/GaitSeek/seek_request` | 0 to 1 | One position for the gaits and the limp: they share phase 0 |
| `parameters/Gait/blend_position` | 0 walk, 1 jog, 2 run | Unchanged |
| `parameters/Limp/blend_amount` | 0 to 1 | 1 at a walk, about 0.5 at a jog or a run. It has the stride of `walk` |
| `parameters/PressRight/blend_amount`, `parameters/PressLeft/blend_amount` | 0 to 1 | One free hand on the wound. 0 while that hand strikes, works, aims or holds a shield up |
| `parameters/Hurt/add_amount` | 0 to 1 | How badly the body is hurt. Fade it to 0 for a fall, a lying body and a rise |
| `parameters/HitHead/add_amount` | 0 to 1 | Reaction to a punch |
| `parameters/HitFold/add_amount` | 0 to 1 | Reaction to a thrust |
| `parameters/HitTurn/add_amount` | 0 to 1 | Reaction to a swing |
| `parameters/HitBack/add_amount` | 0 to 1 | Reaction to a blow from behind, whatever its style |
| `parameters/Windup/add_amount` | 0 to 1 | Zombies only, see below |
| `parameters/Flinch/add_amount`, `parameters/Lean/add_amount`, `parameters/Tired/add_amount` | as before | `Flinch` is the reaction of old; do not add it to a `Hit*` layer |

The order of the layers is: `Loco`, `UpperMix`, `FullMix`, `PressLeft`, `PressRight`, `GuardLeft`, `GuardRight`, then the
additive layers `Lean`, `Tired`, `Hurt`, `Windup`, `Flinch`, `HitHead`, `HitFold`, `HitTurn`, `HitBack`.

- Use one `Hit*` layer at a time and scale its peak with the force of the blow. Its amount follows `flinchSeconds`: 0
  until 0.02, up to the peak at 0.07, back to 0 at 0.3.
- Keep all additive layers at 0 while a body falls, lies or rises. They would push it into the ground.

## Heavy blow

The clip is in seconds, not in fractions of an interval. The wind-up may be longer than the clip:

1. Play 0 to 0.2 as it is.
2. Move slowly from 0.2 to 0.32 for as long as the wind-up is held. The body creeps back a little, so it does not freeze.
3. Play 0.32 to 0.4 at normal speed, so that 0.4 meets the moment in which the host lets the blow land.
4. Play 0.4 to 1.2 as it is. From about 1.0 on it can be cut by a fade.

For a host wind-up of `T` seconds, step 2 lasts `T - 0.28` seconds. The style is that of the light strike of the item
(`strikeStyles`; an empty hand is `punch`).

## Kick, staggers, falls and rises

- `kick` meets the shove at 0.14. It kicks with the near leg.
- A stagger starts at 0 at the moment of the blow. Its first 0.2 seconds are the blow itself, so a short stagger is cut
  off by its fade. Take `stagger_a` and `stagger_b` in turn.
- Every `fall_back_*` goes with every `rise_back_*`, and every `fall_front_*` with every `rise_front_*`. All falls of one
  side end in one and the same lying pose, and the rises of that side start in it. Never join a back fall to a front rise.
- `fall_back_*` is for a push from the front, `fall_front_*` for a push from behind. Do not turn the body for a fall.
- While the body lies, keep the fall clip at 0.8 with `FullMix` at 1. Then switch to the rise at 0 without a fade.
- Start the rise 0.6 seconds before the body may act again. It ends in `idle_ready`, so set `Idle/blend_position` to 1.
- `fall_back_a` is felled like a tree, `fall_back_b` goes over one shoulder, `fall_back_c` sits down first.
  `fall_front_a` goes over hands and knees, `fall_front_b` lands flat. `rise_back_a` pushes up on one hand,
  `rise_back_b` swings up over one knee, `rise_front_a` comes up over one knee, `rise_front_b` over a crouch.
- The clips keep the body and a held bat on the ground. The tip of a knife may go into the soil by a few pixels.

## Wind-up of a zombie

There is no wind-up clip of its own. The strike clip that will land is slowed down, and `windup` lies over it:

1. At the start of the wind-up, request the strike clip (`strike_<hand>_<style>_<a|b>`) in `Full`, or in `Act` if the
   zombie moves.
2. Ease its seek from 0 to `windup_<style>` over the wind-up without its last 0.06 to 0.1 seconds. At the same time raise
   `Windup/add_amount` from 0 to 1, and hold both.
3. In those last 0.06 to 0.1 seconds, move the seek from `windup_<style>` to `contact_<style>` and `Windup/add_amount`
   back to 0. The contact meets the moment in which the host lets the blow land.
4. After the contact, play the rest of the strike clip over the rest of the attack interval.

- If the wind-up is cancelled by a stagger or a fall, set `Windup/add_amount` to 0 within 0.1 seconds.
- The layer is made for the pose at `windup_<style>`: there it puts both feet on the ground. Do not hold it at 1 over
  another part of the strike.
- With weapons in both hands, use the `windup_<style>` of the right hand and let the second blow follow at
  `contact_second`.
- `ch01` has the layer too, but survivors do not use it: they have the heavy blows.
