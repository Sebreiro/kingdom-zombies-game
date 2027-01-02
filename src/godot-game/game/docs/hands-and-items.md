# Hands and item facts

[Godot integration reference](README.md)

## Hands

Specification section 17.14 has the rules. [RunHands](../../core/combat/RunHands.cs) holds them for one hand: its name in a request and in the public state, its own interval, the reason of a refusal, and the join of two melee strikes that begin at most 50 ms apart. A weapon that changes the hand keeps its interval. The buttons of a player always name a hand. An attack without a named hand is the attack of the whole body, as characters without a player make it.

The actions `RightHand` (left mouse button) and `LeftHand` (right mouse button) use what each hand holds, and `CancelShot` (Q) lets a drawn bow down. [FoundationHandInput](../foundation/world/FoundationHandInput.cs) turns the button of one hand into requests; [HandUse](../foundation/world/HandUse.cs) says what the button does with the held thing: `Strike`, `Draw`, `Rest` for the arrows beside a bow, whose button does nothing while the bow is not drawn, and `Ask` for one request whose answer names the reason of the refusal. [FoundationHandsInput](../foundation/world/FoundationHandsInput.cs) joins both hands: while one hand draws the bow, a press of the other button lets the string down. After that the bow button draws again only when it is pressed anew.

A held button strikes again when the own interval of its hand is over. It reads the last strike of that hand from the private status (`LeftStrike` and `RightStrike` of [FoundationHudState](../foundation/hud/FoundationHudState.cs)), not from the public row: after a joined blow that row shows the longer interval of the two. A press while the hand still recovers from its last strike is refused, but when the button stays held, the hand asks once more as soon as it is ready.

[ControlBindingFile](../foundation/controls/ControlBindingFile.cs) reads a stored button of the former action `Attack` as `RightHand`.

[SoundHands](../foundation/sound/characters/SoundHands.cs) and [RigStrike](../foundation/rig/RigStrike.cs) must agree about a strike. The public state names the hand of a player's strike. That hand is drawn and heard alone, with what it holds. When the state names both hands, both classes show one blow that began with the first hand: the right hand lands after 50 ms and the left one after 190 ms. This is for the picture and the sound only; each hand waits for its own interval. A strike without a named hand is the attack of the whole body of a character without a player.

- **Interval.** The host keeps the last strike of each hand, and a save holds it, so a loaded run waits as the saved one. The private HUD header sends the start and the end of each interval, and [FoundationHudState](../foundation/hud/FoundationHudState.cs) turns them into the shade of each hand tile. It also holds the notices of a refused attack, and `RefusedHands` tells which hand tile a notice marks.
- **Rest.** When a player leaves, `Release` in [RunPopulation](../../core/population/RunPopulation.cs) calls `Rest` in [RunPosture](../../core/population/RunPosture.cs), so the next player gets the survivor with the string down and the bag closed.

### Heavy blow and shove

While `HeavyBlow` (Ctrl) is held, a fresh press of a hand that strikes asks for a heavy blow of that hand. [FoundationHandInput](../foundation/world/FoundationHandInput.cs) asks once in each press, and the held button repeats nothing until a new press. A bow draws as ever. `Shove` (F) asks once in each press. [HandRequest](../foundation/world/HandRequest.cs) writes both as requests: a heavy blow is `attack` with `Hand` and `Heavy`, and a shove is `shove` with only the aim.

- **Hand at the landing.** A heavy blow lands only with what the hand held at the press ([RunHeavyBlow](../../core/combat/RunHeavyBlow.cs)). When the hand holds something else by then, or the weapon broke, the blow is lost, and its stamina and its wait stay.
- **On the ground.** A survivor that lies opens no bag: [FoundationBagWorkspace](../foundation/inventory/FoundationBagWorkspace.cs) starts no opening and ends a running one. It moves items only inside its own gear; every other move is answered `Rejected`, and the inventory says "Knocked down. Wait until you stand."
- **Drawn bow.** The host lets the string down for a shove that it accepts and keeps it drawn for one that it refuses. [FoundationHandsInput](../foundation/world/FoundationHandsInput.cs) therefore keeps the bow still until the answer. A fall lets the string down without a request.
- **Stagger and fall.** A held hand waits for `HeldUntil` of [HudStateFight](../foundation/hud/HudStateFight.cs) and strikes on. The shot of a released bow waits for the end of a stagger too.
- **Tiles.** [HudStateTile](../foundation/hud/HudStateTile.cs) decides what the tiles of the hands and of the shove show, in this order: "Down", "Staggered", "Heavy" with a bar that fills while the blow winds up, and the shade of the wait.
- **Notices.** The host answers "Rejected" to a survivor that is down and "Cooldown" to one that staggers. [HudNotices](../foundation/hud/HudNotices.cs) asks the state of the survivor for the true reason, and [HudNotice](../foundation/hud/HudNotice.cs) keeps it while the notice shows.
- **Save.** [SnapshotFightRecords](../../core/snapshot/SnapshotFightRecords.cs) saves the stagger, the fall, the blow that a zombie winds up and the wait of the shove, and refuses values that the rules cannot give. The heavy blow of a player ends with a load, like a drawn bow.
- **Sound of a blow.** A light strike of a survivor and a kick land 50 ms after their start. A heavy blow and a zombie's blow land at the published landing time. [SoundFalls](../foundation/sound/characters/SoundFalls.cs) plays the thud and the rise of a body that was thrown down.
- **Picture of a hit.** [FightEffects](../foundation/fight/drawing/FightEffects.cs) draws the blood, the sparks and the dust. Their numbers stand in the block `blood` of `presentation.json`.
- **Picture page.** [PictureSettings](../foundation/menu/PictureSettings.cs) holds the switches of the blood and of the hit pause with the camera kick. `picture.json` in the folder of each profile keeps them, and the page stands in the settings of the start menu and in the menu of a run; and the shipped values stand in `content/config/local-preferences.json` under `picture`.

## Inventory facts

- [InventoryItemFacts](../foundation/inventory/InventoryItemFacts.cs) gives the facts of an item for the detail card and for the HUD tooltip of a held item, as kinds and values without a word. It takes the damage, the stamina cost and the armor from `content/config/combat.json` and the health and stamina of food from the food document, so a changed number needs no changed text.
- [InventoryTexts](../foundation/inventory/InventoryTexts.cs) turns facts into lines and rows and gives every other text of the inventory, item names and short names too. All of it comes from the text catalog. The name in `items.json` shows on no screen of a run.
- [InventoryItemLabels](../foundation/inventory/InventoryItemLabels.cs) holds the colour groups and the text of the plate on a filled container. [InventoryPaneTiles](../foundation/inventory/InventoryPaneTiles.cs) draws the plate in the lower left corner of the icon. The host sends the count of the items directly inside; a client never counts them.
- A player reads "Durability". The code, the content files, the saves and the network rows keep the name `Condition`.

## Inside of the main building

The picture of the hall has no back wall. [CampArtInside](../foundation/camp/cues/CampArtInside.cs) finds the openings of a picture: every empty cell that the empty space around the picture does not reach from above or from a side. It paints them dark, with a deeper shade under the upper edge and a lighter floor in a doorway. `AddInside` in [FoundationAppearanceAssets](../foundation/world/FoundationAppearanceAssets.cs) makes this picture once for each part and draws it behind the hall, so a new picture of the hall or of its damage needs no new data. [CampArtLayout](../foundation/camp/cues/CampArtLayout.cs) marks the halls of tier 2 and tier 3 in their intact and damaged states. The crates of tier 1, frames, rubble and the scaffold have no inside.
