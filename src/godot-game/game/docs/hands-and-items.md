# Hands, shields and item facts

[Godot integration reference](README.md)

## Hands and shields

Specification section 17.14 has the rules. [RunHands](../../core/combat/RunHands.cs) holds them for one hand: its name in a request and in the public state, its own interval, the reason of a refusal, and the join of two melee strikes that begin at most 50 ms apart. The buttons of a player always name a hand. An attack without a named hand is the attack of the whole body, as characters without a player make it.

The actions `RightHand` (left mouse button) and `LeftHand` (right mouse button) use what each hand holds, and `CancelShot` (Q) lets a drawn bow down. [FoundationHandInput](../foundation/world/FoundationHandInput.cs) turns the button of one hand into requests; [HandUse](../foundation/world/HandUse.cs) says what the button does with the held thing. [FoundationHandsInput](../foundation/world/FoundationHandsInput.cs) joins both hands: while one hand draws the bow, a press of the other button lets the string down. After that the bow button draws again only when it is pressed anew. [ControlBindingFile](../foundation/controls/ControlBindingFile.cs) reads a stored button of the former action `Attack` as `RightHand`.

[SoundHands](../foundation/sound/characters/SoundHands.cs) and [RigStrike](../foundation/rig/RigStrike.cs) must agree about a strike. The public state names the hand of a player's strike. That hand is drawn and heard alone, with what it holds. When the state names both hands, both classes show one blow that began with the first hand: the right hand lands after 50 ms and the left one after 190 ms. A strike without a named hand is the attack of the whole body of a character without a player.

- **Interval.** The host keeps the last strike of each hand. The private HUD header sends the start and the end of each interval, and [FoundationHudState](../foundation/hud/FoundationHudState.cs) turns them into the shade of each hand tile. It also holds the notices of a refused attack.
- **Shield.** [ShieldDefinition](../../core/combat/ShieldDefinition.cs) has the stamina and the durability that a stop costs and the distance at which a character without a player raises a shield. The values come from `shields` in `content/config/combat.json`. The host decides whether a shield is up and whether it stops an arrow or a spit. A raised shield is not saved.
- **Guard pose.** [RigGuard](../foundation/rig/RigGuard.cs) moves the shield of each hand up in 0.12 s and down in 0.18 s. The rig lays the pose over that arm only, so the legs and the other arm go on. The [character-rig tool](../../tools/character-rig/docs/README.md) makes the pose and the pictures of the shield.

## Inventory facts

- [InventoryItemFacts](../foundation/inventory/InventoryItemFacts.cs) writes the details of an item for the detail card and for the HUD tooltip of a held item. It takes the damage, the stamina cost and the armor from `content/config/combat.json` and the health and stamina of food from the food document, so a changed number needs no changed text.
- [InventoryItemLabels](../foundation/inventory/InventoryItemLabels.cs) holds the short names, the colour groups and the text of the plate on a filled container. [InventoryPaneTiles](../foundation/inventory/InventoryPaneTiles.cs) draws the plate in the lower left corner of the icon. The host sends the count of the items directly inside; a client never counts them.
- A player reads "Durability". The code, the content files, the saves and the network rows keep the name `Condition`.

## Inside of the main building

The picture of the hall has no back wall. [CampArtInside](../foundation/camp/cues/CampArtInside.cs) finds the openings of a picture: every empty cell that the empty space around the picture does not reach from above or from a side. It paints them dark, with a deeper shade under the upper edge and a lighter floor in a doorway. `AddInside` in [FoundationAppearanceAssets](../foundation/world/FoundationAppearanceAssets.cs) makes this picture once for each part and draws it behind the hall, so a new picture of the hall or of its damage needs no new data. [CampArtLayout](../foundation/camp/cues/CampArtLayout.cs) marks the halls of tier 2 and tier 3 in their intact and damaged states. The crates of tier 1, frames, rubble and the scaffold have no inside.
