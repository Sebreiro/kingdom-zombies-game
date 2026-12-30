# Quick task 261230-0l7: notes of the effect step for the wiring step

The effect machinery of the fight is complete, but no hit calls it yet. The pure part is in
`src/godot-game/game/foundation/fight`, the part that touches the engine in `game/foundation/fight/drawing`.
Everything is a picture on this machine: nothing is sent and no state changes.

## The one entry point

`RootScene.Fight` is a `FightEffects`. The wiring step calls once for each host hit record:

`internal void Impact(FightImpact impact)`

It starts the spray, the mist, the sparks, the dust, the stains of body and weapon, the hit pause and the kick.
Nothing else has to be called for these. `RootScene` already calls `Advance` each frame and `Reset` when a run ends.

Call it at the latest in the frame in which the drawn blow touches the body. A time a little ahead is fine: every part
waits for it. A hit that is long over must not be passed on, or its spots appear on the ground at once.
There is no protection against the same record twice.

| Field of `FightImpact` | Meaning |
| --- | --- |
| `At` | Game time in milliseconds of the contact, on the clock of `_appearance.Drawn.Elapsed` |
| `X`, `Y` | The place on the body, in pixels of the world layer: 16 for a unit, a greater `Y` is lower |
| `Ground` | The `Y` of the ground below that place; `WorldCamera.GroundWorldPixels` on the flat |
| `Way` | Direction in which the blow travels, `Y` downwards; the length does not matter |
| `Blood` | `Person`, `Zombie` or `Bloater` (the bloater bleeds in `effects.spitColor`) |
| `Damage` | Health that was really lost, after armour. 0 gives no blood and no stain; sparks and dust still come |
| `Force` | `Plain`, `Stagger`, `Down` or `Kill`; `Plain` is the default |
| `Wear` | What is worn at that place: `Nothing`, `Cloth`, `Improvised`, `Plate` or `Helmet` |
| `Distance` | Units to the own survivor; for somebody who only watches, to the middle of the view |
| `Victim`, `Attacker` | Actor IDs for the stain and the pause; null means none |
| `Weapon` | Item ID in the attacker's hand; null for a fist, a kick or an arrow |

The armour share in `blood.drops.armorShares` thins the drops on top of the smaller damage. That is on purpose.

## Hit pause

`Fight.Pause.Drawn(string actor, long elapsed)` gives the drawn time of one actor. Use its result in place of the
game time for the clip of that actor's rig, for each actor in each frame. It stands for 70 ms, then catches up in
210 ms without a jump, and is never more than 70 ms behind. `Impact` holds victim and attacker for every force except
`Plain`. An actor that is held or still catches up is not held again, so a crowd cannot freeze a body.
`Fight.Pause.Hold(string actor, double at)` holds an actor by hand. Do not use the held time for places or for sound.

## Stains

`Fight.Stains.Of(string key, double elapsed)` gives a `FightStain` (`Level` 0 to 1 and `Colour`). The key of a body is the
actor ID, the key of a weapon `StainMemory.Weapon(string actor, string item)`. `Impact` fills both.

Each rig needs one `StainPaint` for its body and one for each weapon picture, from `Fight.Paint(int seed)`; a steady
seed for each actor keeps its spots in place. Then in each frame:

- `Body(IReadOnlyList<Polygon2D> pieces, FightStain stain)` with the visible skin and clothes pieces
- `Weapon(Polygon2D piece, Vector2 grip, FightStain stain)`, where the grip is the hand in the space of the piece; the
  stain is strongest at the far end
- `Clear()` when a rig goes to another actor, and `Dispose()` with the rig

The paint puts its shader material on the pieces, so a piece must not have another material of its own. An unchanged
stain costs nothing. The stain works on skinned pieces too.

## Camera kick

`Impact` calls `Fight.Kick.Kick((double x, double y) way, double strength, double distance, double now)`. The strength is
1 for a kill, 0.9 for a throw, 0.65 for a stagger, and damage / 60 up to 0.5 for a plain hit. The offset is opposite to
the blow and falls off in 150 ms on the clock of the machine. The strongest kick wins; kicks never add up.

`FoundationRoot._Process` calls `Fight.Shake` as its last act, and `Fight.Settle` puts the world back as soon as the
picture is drawn, or at the start of the next frame. So nothing in the game reads the moved place. Moving only the
canvas item of the world does not work: the skins of the rigs are torn apart.

## Switches

- `Fight.Blood`: drops, mist, spots and stains. Off clears what is there. Sparks, dust and fibres stay.
- `Fight.Shock`: hit pause and kick.

Both are on at first. They are plain properties for the settings step.

## Numbers and limits

They are in the block `blood` of `game/content/config/presentation.json`, read by `FightNumbersReader` into
`FightNumbers`. The limit of flying drops is `effects.bloodParticles` = 220. The other limits are 120 spots, 60 sparks
and 60 pieces of dust, 460 in all, in two canvas items. In a full pool of drops new ones are left out, so each drop
gets to the ground. In the other pools the oldest goes first, and the oldest spots fade before that. Impacts are thinned
beyond 9 units and show nothing beyond 20.

## For the checksum step

- `presentation.json` is new in content, so its checksum and every document that stores it are stale.
- `tools/asset-pipeline/cases/data-campaign.cjs`: the expected values are done (220 and the block `blood`). Still open
  there: a section for the group `blood`, the units of the new fields in `SEMANTIC_UNIT_GROUPS`, and
  `REMAINING_FIELD_COUNT` (75 more rows, counted with the rows of the groups and of the array elements).
- The size: `presentation.json` has 1,046,180 bytes, and 1,048,576 is the most that `tools/asset-pipeline/cases/data-foundation.cjs`
  (`read`) and `ContentPack.MaxDocumentBytes` (used in `core/content/CompletedIndexReader.cs` and `PackFields.cs`) take. The 75 rows need
  about 42 KB. So either the limit for this document goes up in all these places, or its documentation gets shorter.
- `fieldDocumentation` in `presentation.json`: the row `/effects/bloodParticles` and the copies in the rows `/effects` and of the
  root still say 0; the root row needs the block `blood` too.
- `docs/content/fields.md`: the same rows. `game/docs/README.md`: a row for the fight effects beside the one for spit
  and splashes.
- The pack `effects-portals.json` keeps `limits.bloodParticles` 0, and so do `tools/asset-pipeline/cases/world.cjs` and
  `game/inspection/world/WorldChecks.cs`, which pin the pack and not `presentation.json`. The three change together or not at all.

The new rows:

`/blood`, `/blood/fullRangeUnits`, `/blood/rangeUnits`, `/blood/personColor`, `/blood/personColor/0`,
`/blood/personColor/1`, `/blood/personColor/2`, `/blood/zombieColor`, `/blood/zombieColor/0`,
`/blood/zombieColor/1`, `/blood/zombieColor/2`, `/blood/drops`, `/blood/drops/base`, `/blood/drops/perDamage`,
`/blood/drops/impactMaximum`, `/blood/drops/killFactor`, `/blood/drops/slowestUnitsPerSecond`,
`/blood/drops/fastestUnitsPerSecond`, `/blood/drops/gravityUnitsPerSecondSquared`, `/blood/drops/smallPixels`,
`/blood/drops/largePixels`, `/blood/drops/largeShare`, `/blood/drops/armorShares`,
`/blood/drops/armorShares/cloth`, `/blood/drops/armorShares/improvised`, `/blood/drops/armorShares/plate`,
`/blood/drops/armorShares/helmet`, `/blood/ground`, `/blood/ground/limit`, `/blood/ground/seconds`,
`/blood/ground/fadeSeconds`, `/blood/ground/opacity`, `/blood/mist`, `/blood/mist/amount`, `/blood/mist/seconds`,
`/blood/mist/pixels`, `/blood/mist/opacity`, `/blood/sparks`, `/blood/sparks/limit`, `/blood/sparks/amount`,
`/blood/sparks/seconds`, `/blood/sparks/fastestUnitsPerSecond`, `/blood/sparks/color`, `/blood/sparks/color/0`,
`/blood/sparks/color/1`, `/blood/sparks/color/2`, `/blood/dust`, `/blood/dust/limit`, `/blood/dust/amount`,
`/blood/dust/seconds`, `/blood/dust/pixels`, `/blood/dust/opacity`, `/blood/dust/color`, `/blood/dust/color/0`,
`/blood/dust/color/1`, `/blood/dust/color/2`, `/blood/fibers`, `/blood/fibers/amount`, `/blood/fibers/seconds`,
`/blood/fibers/fastestUnitsPerSecond`, `/blood/fibers/color`, `/blood/fibers/color/0`, `/blood/fibers/color/1`,
`/blood/fibers/color/2`, `/blood/stains`, `/blood/stains/bodyPerDamage`, `/blood/stains/weaponPerDamage`,
`/blood/stains/seconds`, `/blood/stains/opacity`, `/blood/hitPauseSeconds`, `/blood/cameraKick`,
`/blood/cameraKick/pixels`, `/blood/cameraKick/seconds`, `/blood/cameraKick/fullRangeUnits`,
`/blood/cameraKick/rangeUnits`

## Step 7b: the effects on real hits

### What calls what

1. `FoundationAppearanceCrowd.Project` gives each drawn state to `FightStage.Follow` before the figures take their pose.
   `FightHits` finds the new hits (a changed `Hit.Number`, or a new corpse) and `HitPause.Hold` holds both bodies from the
   contact on when the hit shakes, throws down or kills.
2. The figures take their pose at `HitPause.Drawn`. Their places and the leg speed keep the real time. `BodyPush` and the
   corpse push ask the same function (constructor of `AppearanceTimeline`), so the push waits too.
3. `FightStage.Land` takes the hits whose contact is reached, asks `RigActor.Places` where the body and the weapon are,
   and calls `Fight.Impact` once. The host and a guest run the same code on the same published facts.
4. `RigStains` shows the stains on each rig that had its turn. `RootScene` only passes `Fight` on and connects
   `GameSound.FallClip`.

A hit first seen more than 250 ms after it was counted is silent (join). A body without a figure is too far to be seen.

### Where a hit lands

| Kind | Place | From |
| --- | --- | --- |
| punch | head | nearest point of the flesh circle to the line from hand to knuckles |
| thrust | belly (`Spine`) | the same with the end of the weapon |
| swing | chest, and shoulder for even hit numbers | the same |
| kick | hips | the side of the attacker |
| arrow, spit | the published place, kept on the drawn trunk and head | flies on with its velocity |

A helmet that holds is met on the helmet, not on the face. Worn armour: `IT-18` head; `IT-20`, `IT-19` chest, shoulder
and belly; broken armour is cloth. The contact is 50 ms after the hit for a light blow of a person and for a kick, and at the
hit for a zombie, a heavy blow, an arrow and a spit; with a known attacker it is the contact of that hand.

### The attacker

`FightStriker`: an enemy within 4 units whose blow was due at the hit by `SoundHands.Landed`. Order: weapon fits the kind,
stands on the published side, nearest. One that fails both of the first two is no attacker. A weapon that broke in this blow
still counts. A second hand of the same attack gets its own impact 140 ms later. Without an attacker the hit still shows, and
only the weapon stays clean.

### A kill

The new corpse tells it: an arrow or a spit in `Impacts` within 150 ms, else `FightStriker` at the death. `DeathBlow` asks the
same function first, so the body falls the way the blood flies. A death with neither (hunger, illness) shows nothing. The
corpse keeps the stains and the pause of the character (`Survivor`).

### Decisions

- The lost health is not published. `FightHarm` works it out from `combat.json` and `zombies.json`.
- A shove has no blood, stain or sparks; on clothes it gives dust. Pause and kick stay.
- A stained weapon in the bag stays remembered for its owner, goes on fading, and shows the rest when it is taken again. On
  the ground and with another owner it is clean.
- A fist stains the glove or the bare arm. One picture has one paint, so an arm less stained than the body follows the body.
- The strongest stain covers about half of the clothes (shader factor 0.46, was 0.62): the pictures showed a zombie that was
  brown all over after five blows.
- The sound of a hit asks `FightPlaces` for the armour, so sparks and the clank agree. Before it was by chance. A loss of
  health without a hit still uses chance.
- `SoundHands.KickMilliseconds` is 50 (was 140): the rig starts the kick with the knee up and the foot lands after 50 ms.

### Cost

Drawn on the development PC, 300 bodies near the camera, each hit twice a second: finding and starting the hits takes 0.4 to
0.8 ms a frame, all stains 1.2 to 2.9 ms, with at most 400 pieces and 256 stains. In peace it is 0.01 ms.

### Tests

New: `FightHitsTests`, `FightPlacesTests`, `RigTumbleTests.Falls_NamesTheDrawnClip`. Changed: `FightSoundTests`
`Shove_ThatHits_LandsWithTheDrawnFoot` and `RealFight_HeavyBlowThenShove_IsHeardAtTheContacts` expect the kick at 50 ms
instead of 140, because that is what the rig draws.
