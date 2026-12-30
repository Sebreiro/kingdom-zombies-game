# Quick task 261230-0l7: notes of the controls step

## Actions and keys

| Action | Default | Name on the controls page | Stored name | Name in the content |
| --- | --- | --- | --- | --- |
| Heavy blow | Ctrl, held | `Heavy blow (hold + hand)` | `HeavyBlow` | `heavy-blow` |
| Shove | F | `Shove` | `Shove` | `shove` |

Both stand after "Left hand" and before "Cancel shot", work in the world only, and can be changed and stored like the others. Ctrl is also "Quick transfer", which works in the panels only, so the two do not conflict. A stored file without the new actions gets their defaults; when another action already has that button, the new action stays without one and the page names it, as for every older new action.

## How the requests are sent

- `HandRequest` writes the bodies. A heavy blow is `attack` with `AimX`, `AimY`, `Hand` and `Heavy: true`. A shove is `shove` with `AimX` and `AimY`.
- A fresh press of a hand while "Heavy blow" is held asks for one heavy blow of that hand. The held button asks for nothing more. The normal repeat starts with the next press. A bow draws, and the arrows beside it do nothing, as before.
- A press of "Shove" sends one request. The input is the same for the host's player and for a guest.
- Under a panel, the bag, the menu or another window nothing is sent; a button that was down before counts again only after a new press.
- A drawn bow keeps still until the host has answered a shove: accepted means the string is down, refused means the draw goes on. Without an answer in 500 ms the string is let down.
- A hand that is held through a stagger or a fall strikes on when the survivor can fight again. A fall ends a draw. The shot of a bow released during a stagger waits for its end.

## Tiles

The row is: left hand, right hand, shove (x 252, 108 wide), ready arrows (x 368), four food slots (from x 484), Open inventory (x 776), notice (x 958, 298 wide, two lines when needed).

| State | Hand tiles | Shove tile |
| --- | --- | --- |
| Ready | the held item | the button, such as `F` |
| Heavy blow winds up | `Heavy` and an orange bar that fills | no change |
| Waiting | the item and the shade of the wait, the longer one after a heavy blow | the button and the shade of the wait |
| Staggered | `Staggered`, full shade | `Staggered`, full shade |
| Down | `Down`, full shade | `Down`, full shade |

"Down" wins over "Staggered", which wins over the wind-up and the wait. The shade of these three tiles is lighter than the one of the food, because the old one could not be seen on a tile without an item.

## Notices and texts

- `Attack cooling down.`, `Not enough stamina to attack.`, `Shove cooling down.`, `Not enough stamina to shove.`: as before this step.
- `Staggered. Wait a moment.`: a refused attack or shove while the survivor staggers.
- `Knocked down. Wait until you stand.`: a refused attack, shove or food use while the survivor is down.
- Tiles: `Shove`, `Heavy`, `Staggered`, `Down`.
- Menu and start menu: `Picture`. Page: title `Picture`, note `What a hit shows. The settings are saved on this computer.`, buttons `Blood: On`, `Blood: Off`, `Hit pause and camera kick: On`, `Hit pause and camera kick: Off`, `Back`, hint `Up / Down: choose. Enter: change. Esc: back.`
- Failed save: `These settings could not be saved. They stay in use until you close the game.`
- Text catalogs: `{binding} — heavy blow`, `{binding} — shove`.

## Switches

`PictureSettings` sets `Blood` and `Shock` of `FightEffects` at the start and at once after a change. The shipped values stand in `content/config/local-preferences.json` under `picture` (`blood`, `hitPauseAndCameraKick`, both true). The choice is saved in `picture.json` in the profile folder, beside `preferences.json` and the file of the buttons: `{"schema":1,"picture":{"blood":true,"hitPauseAndCameraKick":true}}`.

## For the checksum step

Changed content files, with stale pins:

- `src/godot-game/game/content/config/local-preferences.json` (two bindings, block `picture`, its field documentation: 121 to 133 fields)
- `src/godot-game/game/content/config/survivors.json` (`controls.heavyBlow`, `controls.shove`)
- `src/godot-game/game/content/schema/fields-foundation.json` (two fields and the copies of the defaults)
- `src/godot-game/game/content/text/en.json` and `src/godot-game/game/content/text/expanded.json` (two rows, new source paths of the bindings)

Changed expected values in the validators: the bindings, the `picture` block and the field count (1286 to 1298) in `src/godot-game/tools/asset-pipeline/cases/data-campaign.cjs`, and the bindings in `src/godot-game/tools/asset-pipeline/cases/data-foundation.cjs`.

Still to do there:

- The field count in `src/godot-game/tools/asset-pipeline/cases/text-data.cjs`: twelve more fields in the local preferences and two more in the survivors.
- `docs/content/fields.md`: the rows of the new fields.
- The copies of specification section 13.2 in the content files, after the specification has changed.
- `src/godot-game/game/docs/README.md` is unchanged, because a copy of it is pinned. Its text about the menu pages does not name the Picture page and `picture.json` yet.

## What the documents must say

- Specification 13.2, controls table: a row with the exact label `Heavy blow of a hand` and the default `Ctrl`, and a row with the exact label `Shove` and the default `F`. `data-foundation.cjs` finds the rows by these labels.
- Specification 13.2 or the part about local settings: the two switches, both on at first, saved on the computer of the player. The new fields name section 13.2 as their source; name the other section in `SECTIONS` of `data-campaign.cjs` if the rule goes elsewhere.
- UI documents: the shove tile, the states and words of the three tiles, the two notices, the Picture page and its button in the start menu, which now has Sound, Picture and Controls in one row.

## Decisions

- The switches have their own page "Picture". The sound page is about volumes, and no other settings page exists.
- They have their own file. `preferences.json` belongs to the sound code, which this step must not touch and which rewrites the whole file.
- A heavy press that the host refuses is not sent again. The player presses again.
- The host does not tell why it rejects a request, so the HUD names the reason from the state of the survivor. A rejection without a known reason shows no notice, as before.
- The tile of the shove is as wide as a hand tile, so that "Middle mouse" fits. The notice got narrower and can use two lines.
