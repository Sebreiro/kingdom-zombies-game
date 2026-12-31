# KingdomZombies — Version 0.1 specification

**Status:** Scope specified, with a proposed baseline for playtesting.

**Last updated:** 2026-11-17.

**Camp-work amendment, creator decisions 2026-11-17:** Civilian jobs may work outside camp in safe reachable daylight territory; role changes require the NPC back at the main building, with cargo and obsolete role equipment deposited before new duties. Valid construction, rebuild and upgrade completion restores full health at the original price and work quantity. Repairs use one fixed fee per structure/tier to restore full health, including damage taken during that active repair order, with no extra charges; the order ends at full health. These decisions supersede earlier inside-only work, damage-preserving completion and bounded/extra-charge repair wording. The numerical defaults remain configurable working balance.

**Deliverable:** This single document, specs/0.1/initial-spec.md.

This specification describes the game independently of engine, programming language, networking library, or implementation technology. Confirmed creator decisions define the feature scope. Tables marked **Proposed baseline** supply initial designer-editable values; they are not claims of tested balance. Supporting decisions not individually selected during discovery are identified in section 16.

The intended result is a complete playable game, including its beginning, progression, victory, defeat, saving, multiplayer, interface, art, and sound. Development schedule and learning milestones are outside this specification.

**Navigation:**

- [Scope](#1-product-and-scope), [run lifecycle](#2-run-lifecycle-leadership-and-outcomes), and [world/time](#3-world-time-exploration-and-camp-boundaries).
- [Characters/combat](#4-survivors-movement-recovery-and-combat), [inventory](#5-inventory-equipment-items-and-corpses), and [economy/recruitment](#6-economy-food-and-recruitment).
- [NPCs and armies](#7-npc-roles-equipment-work-and-army-orders), [buildings](#8-main-building-walls-towers-and-paid-work), and [zombies/portals](#9-zombies-loot-portals-and-escalating-attacks).
- [Multiplayer](#10-multiplayer-and-session-behavior), [saving](#11-saving-loading-and-configuration-changes), and [configuration](#12-designer-configuration).
- [Interface/presentation](#13-interface-controls-art-sound-and-translation), [finished criteria](#14-definition-of-a-finished-01-release), [references](#15-supplied-references-and-inspected-material), and [proposed decisions](#16-proposed-supporting-decisions-and-balance-review).

## 1. Product and scope

KingdomZombies is a side-view 2D survival and camp-management game inspired by Kingdom Two Crowns. Players travel left and right, recruit survivors, manage real inventories, build defenses, survive zombie attacks, and destroy the portals threatening one shared camp.

| Subject | Required 0.1 behavior |
| --- | --- |
| Platforms and input | Windows and Linux PCs; keyboard and mouse; one computer per player. |
| Players | Solo or 1–4 cooperative LAN players, including the host. Equal camp-management permissions; no PvP or friendly damage. |
| World | One handcrafted map, with fixed terrain, building sites, and six portals: three on each side of camp. |
| Exploration | Active portals block players and camp NPCs from travelling farther. Destroying a portal opens the route beyond it. Zombies can pass through their own portals. |
| Core progression | Recruit and equip survivors, earn money, clear trees, expand walls, upgrade the main building and defenses, and assault portals. |
| Victory | Destroy all six portals. Victory is awarded immediately, even with zombies still alive. Players may continue or return to the menu. |
| Defeat | Main building destroyed, or no living controlled or eligible recruited survivor remains. |
| Intended run | Approximately 2–3 hours of active play under the default balance; saving and resuming supported. This is a playtest target, not a timer. |
| Scale | Roughly 60–100 mature camp survivors and up to about 300 active zombies. |
| Performance | 30 FPS at 1920×1080 on the creator's PC at the specified four-player population/battle scale. |
| Presentation | Pixel-art side view guided by the supplied references; visible equipped clothing, armor, and weapons. |
| Language | English content in 0.1, prepared for future translations. |
| Audio | Gameplay sound effects and ambience. No music in 0.1. |
| Onboarding | No tutorial. Ordinary labels, tooltips, feedback, and a controls reference are included. |
| Future multiplayer | A replaceable multiplayer-service boundary must allow later Steam and Epic support without rewriting gameplay rules. Their integration is outside 0.1. |

### 1.1 The playable loop

1. During daylight, sell surplus food, withdraw money, recruit, assign jobs, equip survivors, build or repair, and collect loot.
2. Expand toward the next portal by paying for tree clearing and construction at marked sites.
3. Use the player characters and paid warrior squads to attack portals. Attacking can provoke defenders; destroying one provokes retaliation.
4. At night, civilians withdraw into safe camp territory while warriors, towers, and players defend.
5. Recover belongings from casualties, replenish equipment from zombie loot, and repeat at increasing difficulty.
6. Destroy the final portal to win. In continued play, remaining zombies stay dangerous until killed; no portals return.

### 1.2 Explicit exclusions

- Additional islands, travel between maps, procedural terrain, and competing camps.
- Homeless survivors, external recruitment camps, and recruitment encounters outside the main building.
- Controller support, split-screen, online matchmaking, platform accounts, and host migration.
- Firearms, crossbows, shields, parrying, combat rolls, and mounts.
- Hunger, thirst, infection, detailed injuries, survivor aging, and reproduction. The blood, the limp and the bent body of section 17.15 are pictures only; bleeding as damage over time stays excluded.
- Crafting, raw material harvesting, clothing-to-rag conversion, cooking, and equipment shops.
- Equipment repair, recoverable fired arrows, and gameplay acid hazards.
- Tutorial sequences, music, and additional translated language content.
- An in-game balance editor and live configuration reload.
- Character classes, experience levels, skill trees, and other progression beyond the specified camp, equipment, and wave systems.

## 2. Run lifecycle, leadership, and outcomes

### 2.1 Starting a run

**Confirmed defaults:** six recruited survivors total, ten-minute days, five-minute nights, one opening night without scheduled waves, and escalation every three days.

A new run starts at dawn on day 1 with the tier-1 main building, an empty construction landscape at the marked sites, and six living portals. Each starting player takes a different survivor; the rest are unassigned. Starting players do not add survivors or duplicate supplies. Every starting survivor has the same basic outfit described below; further starting supplies are in the shared stash.

**Proposed baseline — initial stash, identical for 1–4 players:**

| Item | Quantity | Initial state |
| --- | ---: | --- |
| Money | 2000 | Physical currency: four stacks of 500. |
| Wooden club | 5 | Full durability. |
| Bow | 5 | Full durability. |
| Arrows | 240 | Eight stacks of 30. |
| Small backpack | 5 | Empty. |
| Belt with pouches | 5 | Empty. |
| Berries | 20 | Two stacks of 10. |
| Fruit | 10 | Two stacks of 5. |
| Meat | 10 | Two stacks of 5. |
| Knife | 5 | Full durability. |
| Machete | 5 | Full durability. |
| Metal bat | 5 | Full durability. |
| Basic shirt | 5 | Empty. |
| Trousers | 5 | Empty. |
| Coat | 5 | Empty. |
| Cap | 5 | Clothing without durability. |
| Face covering | 5 | Clothing without durability. |
| Gloves | 5 | Clothing without durability. |
| Boots | 5 | Clothing without durability. |
| Protective helmet | 5 | Full durability. |
| Improvised body armor | 5 | Full durability. |
| Plated body armor | 5 | Full durability. |
| Small pouch | 5 | Empty. |
| Field backpack | 5 | Empty. |
| Hammer | 10 | Full durability. |
| Axe | 10 | Full durability. |
| Wood | 5 | One stack of 5. |
| Potatoes | 5 | One stack of 5. |
| Metal scraps | 5 | One stack of 5. |
| Cloak | 5 | Clothing without durability. |

Starting survivors and purchased recruits wear a basic shirt, trousers, and boots. The shirt and trousers supply small pockets. They carry no personal money, food, weapon, ammunition, armor, or backpack unless equipped from the stash. Purchased recruits do not replenish the initial stash.

### 2.2 Leadership and death

- Each player controls one ordinary recruited survivor who can fight, carry items, and die.
- A cosmetic crown identifies player control alongside normal headgear. It occupies no equipment slot and never becomes loot.
- On death, the character's actual belongings remain on the corpse. Nothing is copied to the successor.
- After death, the Respawn button enables after the configured one-second baseline. Pressing it requests a random living recruited survivor not controlled by another player, respecting earlier queued requests. Equipped gear, current health/stamina, location, and carried items are preserved; time passing alone does not transfer control.
- If no successor is available, a valid Respawn request enters the waiting queue. The player can follow living teammates while waiting, and a newly available eligible survivor automatically completes the queued request. A player who has not requested Respawn remains unassigned.
- A character cannot be assigned to two players, including after simultaneous deaths or purchases.
- Unbuilt tower guards, built-in tower archers, wildlife, corpses, and the option to buy a survivor are not eligible successors.
- Succession does not create a recruit, heal someone, restore ammunition, teleport the successor, or remove that survivor's actual gear.

**Creator amendment, 2026-11-17:** The one-second post-death timer enables Respawn; explicit confirmation is required before assignment or entry into the waiting queue. Waiting requests receive available survivors in request order, with player-slot order for equal authoritative request times and random selection among eligible survivors for each assignment. The camera moves smoothly to nearby successors and cuts directly to distant ones. Spectating follows other players' living survivors using Previous/Next and a compact teammate list; it does not offer a free camera. The previous NPC job is suspended during control and remembered. A reconnecting player's available previous survivor takes priority for that reconnecting player.

### 2.3 Victory, defeat, and continued play

Destruction of the last portal awards victory immediately. It does not wait for the remaining zombies to die, and it does not remove them. Remaining zombies no longer retreat at dawn and remain until killed. Pending spawns from destroyed portals are canceled; existing enemies and corpses remain.

Main-building destruction immediately defeats the camp. Independently, losing all living controlled and eligible recruited survivors defeats the camp. Money in the stash or unused recruitment capacity does not postpone defeat.

**Proposed supporting rules:**

- A victory overlay offers Continue and Main menu while the world continues running. It also warns that surviving zombies remain dangerous.
- A guest choosing Main menu leaves the session; the host choosing it saves and closes the session for everyone.
- Defeat ends active play and offers loading an earlier save, starting a new run, or returning to the menu. There is no paid revival or resurrection.
- If victory and defeat conditions first become true in the same resolved gameplay moment, defeat takes precedence.
- A victory already awarded is retained in the run record. A subsequent camp defeat during continued play ends that continuation without erasing the earlier victory.
- Loading an earlier save is allowed; this is not an ironman mode.

## 3. World, time, exploration, and camp boundaries

### 3.1 Handcrafted map

The terrain, sites, plants, and portal positions are authored content. Loot, wildlife placement within authored zones, and attack composition vary between runs. The map has no mandatory platforming gaps for NPCs. The player's jump cannot bypass an active portal.

Distances below use **u**, a design unit approximately equal to a standing survivor's body width. This unit does not prescribe a pixel resolution or engine measurement.

**Proposed baseline — mirrored left/right layout:**

| Feature | Distance from the main building on each side |
| --- | --- |
| Map edge | 320 u |
| Portals, nearest to farthest | 100 / 190 / 280 u |
| Wall sites | 25 / 75 / 155 / 245 u |
| Standalone tower sites | 21 / 71 / 151 / 241 u |
| Tree-clearing groups unlocking the outer site pairs | 50 / 125 / 215 u |
| Berry plants | 10 and 50 u |
| Fruit plant | 16 u |
| Wildlife zones | Centered at 45 / 130 / 230 u, each 15 u wide |

This provides eight wall sites and eight standalone tower sites in total. The first pair on each side is available without clearing. Each farther pair requires its associated trees cleared and all intervening portals destroyed. Forest visuals do not obstruct horizontal walking; their clearing gates construction, creates no wood, and does not remove food plants.

A portal is an uncrossable boundary for survivors while alive, regardless of jump height. Zombies can cross active portals belonging to their faction. A destroyed portal leaves a permanently passable site.

### 3.2 Time and daily events

| Setting | Confirmed default |
| --- | ---: |
| Daylight | 600 seconds |
| Night | 300 seconds |
| Evening lead | 45 seconds |
| Opening scheduled-wave-free days | 1 |
| Escalation interval | 3 days |
| Regular waves | One per selected portal per eligible night: on each side, the surviving portal nearest to the main building |

**Proposed boundary convention:** days 1–3 are stage 0; day 4 begins stage 1; day 7 begins stage 2; day 10 begins stage 3. Stage changes occur at dawn. The first scheduled attack is night 2. Opening grace never suppresses provoked defenders or retaliation.

At dawn, perform each daily event once: advance the day, update the stage, refill plants, introduce the day's wildlife batch, order eligible zombies to retreat, and autosave. Loading or late joining must not repeat those events.

The world never pauses during active play, including solo play, inventory management, save menus, camp menus, and the victory overlay. Startup/loading and a finished defeat are not active gameplay.

### 3.3 Safe territory and retreat — proposed supporting rules

- Each side's outermost completed, living wall defines that side's camp border. A tower alone does not expand the border.
- Without a living wall on a side, the main-building refuge extends 12 u in that direction.
- Losing an outer wall moves that border back to the next surviving inner wall, or to the refuge if none remains. Old walls remain useful.
- Safe interior civilian work requires being inside the current borders with no zombie at or within 12 u. In daylight, every civilian job may also work outside the borders when both its route and work location are reachable, do not cross an active portal, and are clear of zombies at or within 12 u. Being inside a wall is insufficient when enemies have breached it. Exterior work permission does not grant outside-camp natural health recovery.
- At nightfall, civilian exterior work stops. NPCs retreat toward safe interior positions and may perform safe interior tasks.
- On detecting daytime danger, civilian workers, gatherers, hunters, and loot carriers abandon the task and flee. They fight only if escape is blocked, then resume fleeing when a route opens.
- Warriors retain their combat role, including while hauling during otherwise idle time.
- Retreat does not teleport a character, delete cargo, or make it invulnerable.
- Camp members pass through camp walls; zombies are blocked by them. Allied characters do not obstruct each other's travel or arrows.

### 3.4 Exploration and minimap

Each player has an independent camera following their survivor. The minimap reveals explored areas and displays known portals, defenses, and teammates.

**Proposed supporting rules:** exploration is shared by the camp and revealed within 24 u of any living camp survivor. Previously discovered terrain remains known. The minimap does not expose undiscovered portals or provide live enemy positions through unexplored terrain. Teammates are identifiable by color and player number. Exploration, known portal destruction, and known defenses persist through saves and are included for late joiners.

## 4. Survivors, movement, recovery, and combat

### 4.1 Character attributes — proposed baseline

| Setting | Value / behavior |
| --- | --- |
| Survivor maximum health / stamina | 100 / 100 |
| Walk / sprint speed | 3 / 5 u per second |
| Backward walk speed | 2 u per second, facing away from the direction of travel; no sprint |
| Jump | 1.5 u maximum height; 0.8-second airborne duration on level ground |
| Air movement | 75% of ground walk control |
| Sprint stamina cost | 10 per second |
| Jump stamina cost | 12 per jump |
| Natural stamina regeneration | 14 per second after 0.5 seconds without a stamina-spending action |
| Safe-camp health regeneration | 2 per second after 5 seconds meeting the safe-rest conditions |
| Safe-rest conditions | Inside camp, no enemy within 12 u, and not sprinting, jumping, or attacking; ordinary walking is allowed |
| Food-use cooldown | 2 seconds; food applies its recovery immediately |
| Interaction distance | Main building 4 u; NPCs, corpses, sites, and rally points 3 u |
| Soft / severe carried-load thresholds | 20 / 35 kg |
| Load effect | Between thresholds, walking/sprinting speed declines to 55% and action stamina cost rises to 150% |
| At or above severe load | No sprint or jump; walking remains possible at the minimum speed |
| Empty-corpse removal delay | 180 seconds after the inventory becomes completely empty |

Health does not naturally regenerate outside the safe-camp conditions. Stamina can recover outside camp and during fights; combat alone does not suppress it. A spending action interrupts regeneration for its configured delay. Actions require sufficient stamina; walking never requires stamina.

Weight includes equipped items and every nested item exactly once. Weight never substitutes for grid capacity. Extremely heavy characters can still walk. Health and stamina are clamped to their maxima when food is consumed.

### 4.2 Combat rules

- Melee attacks strike in the facing direction. Bows follow the mouse and fire manually.
- Empty hands permit a fist attack. A single melee weapon produces one weapon attack. With two one-handed weapons, one input swings both together.
- A survivor that a player leads uses each hand on its own: each hand has its own button, its own interval and its own stamina cost (section 17.14). The rule for two weapons in the line above, and the dual attack below, are for characters without a player.
- Every melee attack has a force and every survivor and zombie has a weight. A blow with more force than the weight of its target pushes the target away and makes it stagger, and a much stronger one throws it down. A melee blow of a zombie does not hurt at its start: it winds up first, lands later and can miss. A survivor that a player leads can also strike a heavy blow and shove. Section 17.15 has these rules.
- A bow occupies one hand; only an arrow stack may occupy the other hand.
- Players manually refill the arrow-hand stack. Carried reserve arrows do not automatically feed a player's bow.
- Ordinary NPCs and zombies also consume actual arrows. Their automatic handling may transfer reserve stacks into the arrow hand; it creates no ammunition.
- When an ordinary NPC runs out of arrows or breaks a weapon, it uses another usable carried weapon or fists during the immediate fight, then visits the stash to restock when safe.
- Zombies without usable ammunition/weapons fall back to usable carried weapons or unarmed attacks; they cannot use the camp stash.
- Fired arrows are permanently spent. They cannot be recovered from the ground, a target, or a corpse. Tower shots cannot generate loot.
- Friendly attacks cause no allied damage. Friendly arrows pass through allies and camp defenses. Enemy arrows strike and damage the defense blocking their path.
- Spit hits the first survivor or defense in its path and stops. It has no area damage or lingering effect.
- Bloater death acid is cosmetic, including stains on walls and ground. It causes no damage, status effect, slowdown, durability loss, or movement obstruction.

**Proposed supporting rules:** melee hits one eligible target per weapon swing; both weapons may hit the same target. A dual attack uses the slower weapon's interval and the sum of both stamina costs. Armor applies to each hit separately. Arrows and spit stop at solid terrain. Zombies ignore their allies with attacks. At most six melee zombies can strike one structure and three can strike one survivor at the same time; other melee attackers approach or wait for a position.

### 4.3 Attacks and protection — proposed baseline

| Attack / item | Damage | Interval | Reach / projectile | Stamina | Durability | Force |
| --- | ---: | ---: | --- | ---: | --- | ---: |
| Survivor fists | 8 | 0.7 s | 1.0 u melee | 3 | Not an item | 1 |
| Knife | 10 | 0.5 s | 1.1 u melee | 4 | 120 | 1 |
| Wooden club | 18 | 0.9 s | 1.4 u melee | 7 | 150 | 3 |
| Machete | 26 | 0.75 s | 1.5 u melee | 8 | 180 | 2 |
| Metal bat | 32 | 1.1 s | 1.6 u melee | 10 | 220 | 4 |
| Bow | 22 | 1.2 s | Arrow speed 25 u/s; lifetime 4 s; falls 11.2 u/s²; full draw 0.8 s, from 30% speed | 6 | 160 | — |
| Spitter natural spit | 12 | 3 s | Range 16 u; speed 8 u/s; lifetime 3 s | 6 | Not an item | — |
| Hammer | 14 | 0.8 s | 1.1 u melee | 5 | 150 | 2 |
| Axe | 22 | 1.0 s | 1.4 u melee | 8 | 180 | 3 |

The interval and the stamina in the table belong to the hand that attacks when a player leads the survivor (section 17.14). The force decides whether a hit pushes, staggers or throws down its target (section 17.15). An arrow and a spit have no force.

Melee weapons lose one durability per successful weapon strike; bows lose one per shot. A dual attack wears each weapon that successfully hits. No critical hits, headshots, penetration, or bleeding are required in 0.1. Blood is a picture and takes no health (section 17.15).

| Armor | Damage reduction while usable | Maximum durability | Wear |
| --- | ---: | ---: | --- |
| Improvised body armor | 20% | 100 | 20% of incoming raw damage |
| Plated body armor | 40% | 200 | 20% of incoming raw damage |
| Protective helmet | 10% | 100 | 10% of incoming raw damage |

Protection combines multiplicatively, capped at 60% total reduction. Armor wear is calculated from the same raw hit, without increasing the damage dealt. Zero-durability weapons cannot make weapon attacks; zero-durability armor provides no protection. Broken items remain real items. Ordinary clothes, bags, and belts do not wear out in this baseline, so losing durability cannot delete a storage grid. Equipment cannot be repaired.

## 5. Inventory, equipment, items, and corpses

### 5.1 Common inventory contract

Players, ordinary recruited NPCs, and zombies use the same item, grid, equipment, weight, and durability rules. Wildlife has loot inventories but no human equipment slots. Built-in tower archers are structural components and are the explicit exception to character inventories.

- Items have persistent identities and rectangular footprints. Compatible items stack and can be split; eligible items rotate 90 degrees.
- Character capacity is finite. Worn clothing pockets, belts, pouches, and backpacks provide storage.
- Filled bags may be placed inside other bags if they fit, up to a configurable nesting depth.
- An item has exactly one owner/location. It cannot be both equipped and stored, nor appear in two inventories.
- A container cannot contain itself directly or indirectly.
- Opening a permitted inventory reveals contents immediately. Transfers and equipping have no search delay or action timer.
- Dragging previews a move; the actual transfer happens only when a valid destination accepts it. Closing a window or losing access cannot discard the dragged item.
- Moving or dropping a storage-bearing item also moves its contents. Unequipping clothing does not leave its pockets behind.
- An invalid placement, split, equipment combination, purchase, or conflicting shared transaction fails clearly without item loss, duplication, or a charge.
- Nearby players may inspect living recruited NPCs, transfer items, and change equipment. This does not freeze the NPC or lock its gear against later automatic upgrades.
- Other player-controlled inventories are private to their controllers. Players share through the stash or intentional ground drops; a separate trade window is not required.
- Dropped items enter a nearby loot pile using the same persistence and transfer rules. They are not automatically destroyed.
- A container that holds items shows their number on its icon, and the details of an item name its costs and effects (section 17.14).
- Stash pages, corpse contents, equipped items, and nested storage preserve item identity and current quantities/durability through death and saving.

### 5.2 Slots and storage — proposed baseline

| Location | Rule / capacity |
| --- | --- |
| Headwear | One cap or helmet |
| Face | One face covering |
| Torso clothing | One shirt or coat, including its pocket grid |
| Legs | One pair of trousers, including its pocket grid |
| Body armor | One armor item, separate from clothing |
| Gloves / boots | One pair in each slot |
| Backpack | One backpack, retaining its contents |
| Belt | One belt with pouch storage |
| Cloak | One cloak over all other clothing |
| Left / right hand | One compatible held item each; bow permits only arrows opposite it |
| Quick slots | Four references to food stacks in carried storage; no duplicate storage or independent supply |
| Stash page | 10×10 cells; unlimited pages created as needed |
| Maximum nested containers | Three container levels; a worn container or container directly on a stash page is level 1 |

Pocket grids are provided by the worn items, not by an invisible unlimited personal inventory. With a starter shirt and trousers, a survivor has a 2×1 shirt pocket and a 2×2 trouser pocket. Storage inside an unequipped garment still exists, but the garment must itself have a valid inventory location.

All equipped wearables and weapons must be represented on the player, NPC, or zombie. Normal visual layering can cover underclothes; inventory changes must update the world appearance. The crown remains visible with normal headgear. A bag merely carried inside another bag is not shown as an extra worn backpack.

Quick-slot references follow the actual stack. Removing it from the character, consuming it, or losing it invalidates the reference. Another similar stack is not silently substituted. NPCs use their automatic food rules instead of player quick slots.

### 5.3 Required item roster — proposed baseline

Dimensions are width×height in cells; weights are per individual item. Clothing pairs are single items. Every footprint below may rotate. Identical consumables stack only with matching definition and state; equipment and filled containers do not stack.

| Item | Footprint | Maximum stack | Weight | Purpose / storage |
| --- | --- | ---: | ---: | --- |
| Money | 1×1 | 500 | 0.001 kg | Physical primary currency |
| Arrows | 1×2 | 30 | 0.03 kg | Opposite-hand ammunition stack |
| Knife | 1×2 | 1 | 0.3 kg | One-handed melee |
| Wooden club | 1×3 | 1 | 1.2 kg | One-handed melee |
| Machete | 1×3 | 1 | 0.8 kg | One-handed melee |
| Metal bat | 1×4 | 1 | 2 kg | One-handed melee |
| Bow | 2×4 | 1 | 1.2 kg | Bow-hand item |
| Berries | 1×1 | 10 | 0.1 kg | Food |
| Fruit | 1×1 | 5 | 0.2 kg | Food |
| Meat | 1×2 | 5 | 0.4 kg | Food |
| Basic shirt | 2×2 | 1 | 0.3 kg | Torso; 2×1 pocket |
| Trousers | 2×2 | 1 | 0.6 kg | Legs; 2×2 pocket |
| Coat | 2×3 | 1 | 1 kg | Torso; 2×2 pocket |
| Cap | 2×1 | 1 | 0.1 kg | Headwear; no protection |
| Face covering | 1×1 | 1 | 0.05 kg | Face; cosmetic |
| Gloves | 1×1 | 1 | 0.1 kg | Gloves; cosmetic |
| Boots | 1×2 | 1 | 0.8 kg | Boots; cosmetic |
| Protective helmet | 2×2 | 1 | 1 kg | Headwear; armor profile in section 4 |
| Improvised body armor | 2×3 | 1 | 3 kg | Body armor |
| Plated body armor | 3×3 | 1 | 7 kg | Body armor |
| Belt with pouches | 2×1 | 1 | 0.3 kg | Belt; 4×2 grid, visibly worn pouches |
| Small pouch | 1×2 | 1 | 0.15 kg | Portable container; 2×2 grid |
| Small backpack | 2×3 | 1 | 0.8 kg | Backpack; 4×4 grid |
| Field backpack | 3×4 | 1 | 1.8 kg | Backpack; 5×6 grid |
| Hammer | 1×2 | 1 | 0.8 kg | Hand tool for building work |
| Axe | 1×3 | 1 | 1.4 kg | Hand tool for sawmill work |
| Wood | 1×2 | 10 | 1 kg | Material |
| Potatoes | 1×1 | 10 | 0.15 kg | Food |
| Metal scraps | 1×1 | 10 | 0.3 kg | Material |
| Cloak | 2×3 | 1 | 1.2 kg | Cloak; worn over the other clothes |

This is a 30-definition initial item set, plus unarmed attacks. Names, footprints, capacities, weights, appearance assignments, compatibility, and stats belong in configuration. No equipment-selling service is included; the sale menu accepts food only.

### 5.4 Shared stash and access

**Delivery timing amendment, creator instruction 2026-11-16:** Stash and inventory filtering are deferred to Phase 12. Earlier gameplay increments, including Phase 6, provide no filtering controls. Page navigation, local access, deliberate placement, quick transfer and automatic placement remain required earlier. Name/type filtering below remains a final-scope obligation, tracked separately as INV-14; earlier complete-interface/release wording does not claim this feature before Phase 12 acceptance.

The main-building stash is shared by every player and ordinary recruited NPC. It has unlimited aggregate space through new pages, independent of building tier. Delivery cannot fail because existing pages are full.

**Proposed supporting rules:**

- Access requires being near the main building. There is no remote stash access.
- The interface supports page navigation, name/type filtering, deliberate placement, and quick transfer with automatic placement.
- Automatic placement first combines compatible stacks, then uses fitting empty spaces, rotating when allowed, then creates a page.
- The shipped page size must fit every supported item; configuration validation rejects definitions that could never enter any page.
- NPCs withdraw actual items and deliver actual cargo. Reservations prevent two actors taking the same item, but do not grant an actor ownership before the transfer succeeds.
- Simultaneous withdrawals, sales, equipping, and corpse looting must produce one consistent result. A losing action receives updated contents and a clear failure message.
- NPCs can equip wearable containers while collecting loot if suitable and available, but cannot ignore capacity or conjure a hauling bag.

### 5.5 Death, hauling, and cleanup

Every ordinary survivor or zombie corpse retains exactly what that individual possessed at death, including worn equipment, money, partly used arrows, food, broken items, and nested contents. Death does not roll fresh loot.

Any non-busy ordinary NPC may haul corpse belongings. Unassigned workers are not the only eligible haulers. A hunter remains a hunter and a warrior remains a warrior after a delivery. Built-in tower guards never haul.

**Proposed hauling rules:**

- Safety and the actor's primary duties take priority. Work outside the walls is daylight-only.
- Reserve items before pickup; remove them from the corpse only when the pickup succeeds.
- Respect grid capacity and load. Return when no more selected loot fits or carried weight reaches 80% of the soft-load threshold.
- Loot priority is money, ammunition, usable combat gear, food, containers, clothing, then broken gear. All are eventually eligible.
- If an item cannot fit, leave it for a better-equipped carrier or player. Do not delete it to complete a task.
- On arrival, cargo enters the shared stash; personal equipment and configured carried reserves remain with the NPC.
- If a carrier dies, its collected cargo remains on its new corpse. Items already removed from the original corpse do not return there.
- Nonempty corpses and loot piles never expire because of age. An empty bag or a broken item still counts as a belonging.
- Once completely empty, a corpse or loot pile expires after 180 seconds. Adding an item cancels that cleanup countdown.
- Cosmetic blood/acid and the physical loot container have separate lifetimes. Visual fading cannot delete loot.

### 5.6 Loading inventories after configuration changes

**Confirmed policy:** load saved layouts as they are and allow items to be taken out. Do not automatically move overflow to the stash, discard belongings, or refuse the entire load merely because size or nesting limits changed.

**Proposed supporting rules:**

- Preserve saved positions, orientation, old display footprints/grid boundaries, and existing containment where needed to make the saved layout readable. Mark incompatible locations as legacy layouts.
- A legacy location permits removal. It does not permit additional invalid placements or deeper invalid nesting.
- Taking an item out uses its current configured footprint and compatibility at the destination. If that destination cannot accept it, the move fails and the item stays at its old location.
- A filled legacy container can be extracted as a unit when the outer placement is legal and does not worsen invalid internal nesting. Its internal legacy placements remain removable.
- An emptied legacy container adopts its current configured grid and restrictions. A stack exceeding a new maximum can be reduced by extracting legal-sized stacks; nothing is silently truncated.
- Existing incompatible hand/slot occupancy is visible and removable. An unusable combination cannot attack or supply protection until made legal.
- Legacy layouts persist through subsequent saves until resolved.
- Missing item definitions or unreadable save data produce an explicit error identifying the missing definition/problem and preserve the original save. The game never substitutes arbitrary items or silently destroys unknown contents.

## 6. Economy, food, and recruitment

### 6.1 Money and spending

Money is a stackable physical item. Corpse money remains on the body; hauled money enters the stash. There is no automatic global treasury balance.

Recruitment, job changes, tree clearing, construction, upgrades, repairs, rebuilding, and rally assaults spend money from the acting player's carried inventory. Stash money must be explicitly withdrawn first. Another player's or NPC's money cannot automatically cover a shortfall.

**Proposed supporting rules:** payments may combine accessible money stacks across the acting player's carried containers. Spend an exact whole-number amount and leave change in its original stacks. A quote displays price and eligibility. Acceptance rechecks funds, capacity, distance, and target state together. An unsuccessful or duplicate action charges nothing. Accepted construction/work orders are not cancelable in 0.1 and do not refund on destruction.

### 6.2 Food — proposed baseline

Food restores both health and stamina and can be used through quick slots. There is no hunger or cooking requirement.

| Food | Health restored | Stamina restored | Sale price each |
| --- | ---: | ---: | ---: |
| Berries | 8 | 15 | 1 money |
| Fruit | 15 | 25 | 2 money |
| Meat | 30 | 40 | 4 money |
| Potatoes | 8 | 15 | 1 money |

The main building has a separate food-sale menu. Only food already in the shared stash can be sold; proceeds are deposited as physical money into that stash. Carried food must be deposited first. Selling does not automatically pay expenses or transfer cash to the seller.

**Proposed supporting rules:** sell a selected quantity at the fixed configured price, with no daily quota. Food consumption, selling, and withdrawal compete for the same real items. NPCs keep three food items when available, eat when health is at or below 60% or stamina at or below 30%, and use a six-second personal eating cooldown. They replenish reserves only when safe. Lack of food causes no starvation damage.

### 6.3 Gathering and hunting — proposed baseline

| Source | Daily availability / behavior |
| --- | --- |
| Each berry plant | Refilled to 8 berries at dawn |
| Each fruit plant | Refilled to 6 fruit at dawn |
| Gathering | 3 seconds per food item; food transferred into the gatherer's inventory |
| Wildlife per authored zone | Up to 2 new rabbits and 1 new deer each dawn |
| Total living wildlife cap | 24; skip excess additions rather than deleting existing animals |
| Rabbit | 15 health; flee speed 4 u/s; corpse contains 2 meat |
| Deer | 40 health; flee speed 4.5 u/s; corpse contains 5 meat |
| Wildlife danger detection | Flee from camp characters within 8 u |
| Hunter operating range | Up to 60 u beyond the current camp border, without crossing an active portal |

Plants refill to their limit, rather than adding that amount to old stock. Remaining wildlife persists; dawn does not duplicate a previously processed batch. A hunter uses actual bow ammunition and collects actual meat from the carcass. Wildlife's meat is its carried loot, not an additional death reroll. Wildlife is not recruitable or eligible for player control.

**Proposed supporting rules:** wildlife does not attack, zombies ignore it, and NPCs do not hunt beyond reachable territory. Food plants are not cleared away with construction trees. Idle non-busy NPCs may haul animal-corpse contents under the common hauling rules.

### 6.4 Main-building recruitment

Survivors can only be bought through the main building. A successful purchase creates one unassigned recruit beside the fire with the basic outfit described in section 2. There are no external survivor camps.

The fireside limit counts **unassigned NPC survivors**, not the entire camp. An unassigned builder or hauler still counts while away working. Assigning a role frees a place even if the assigned NPC is waiting for equipment. Player-controlled survivors do not occupy NPC fireside places.

| Setting | Proposed baseline |
| --- | ---: |
| Recruitment price | 12 money |
| Places at main tier 1 / 2 / 3 | 6 / 8 / 10 |
| Total recruited-survivor cap | 100, including player-controlled characters |
| New-recruit creation | Immediately after the successful purchase |

Buying is blocked at either applicable limit, without charging. Only a completed main-building upgrade increases fireside capacity. Built-in tower archers do not consume population.

**Proposed supporting rules:** voluntarily changing an NPC to unassigned is blocked if it would exceed fireside capacity. An involuntary return to NPC control may temporarily exceed the unassigned limit; the survivor and belongings remain, and additional purchases/unassignments stay blocked until space exists. A waiting player may immediately receive a purchased recruit through normal succession.

## 7. NPC roles, equipment, work, and army orders

### 7.1 Roles — proposed baseline prices and equipment

| Role | Assignment price | Required equipment / primary work |
| --- | ---: | --- |
| Unassigned | 0 to change back from another role | No tool required; idle hauling |
| Gatherer | 8 | No tool required; gather reachable food and deliver it |
| Hunter | 15 | Usable bow and arrows; hunt wildlife, collect meat, and deliver it |
| Melee warrior | 15 | Usable one-handed melee weapon: metal bat, machete, axe, wooden club or knife; defend and join assaults |
| Warrior archer | 15 | Usable bow and arrows; defend and join assaults |
| Worker | 8 | Usable hammer; paid construction, repair, clearing, and idle hauling |
| Lumberjack | 10 | Usable axe; saw wood in the sawmill and deliver it |
| Workshop master | 12 | No tool required; make the queued products in the workshop and deliver them |

Recruitment initially grants the unassigned role without an additional job charge. Changing to a different role costs that role's configured price. Selecting the current role does nothing and costs nothing. No recurring wages are included.

Only living uncontrolled NPC recruits that have returned to the main-building/fireside area can be assigned through the local main-building people menu. A remote NPC cannot change role merely because the menu is open, and controlled survivors cannot be reassigned. Before beginning new duties, the NPC deposits collected cargo and returns obsolete role equipment to the stash, preserving personal equipment, applicable reserves, contents and condition. If essential equipment is missing, display Waiting for equipment rather than creating it. The role remains assigned.

### 7.2 Automatic equipment and supplies

NPCs automatically obtain suitable gear from the stash and switch to better suitable equipment whenever safe, even if the previous equipment was manually chosen by a player. There are no equipment locks in 0.1.

**Proposed supporting rules and baseline:**

- Equipment changes require an actual stash visit. NPCs do not teleport supplies from storage.
- Upgrade decisions occur no more than once every 20 seconds per NPC, only outside immediate danger.
- Melee preference: metal bat, machete, wooden club, knife. Archer/hunter preference: usable bow. A role preference must not equip a bow on a melee-role NPC as its primary weapon.
- Prefer better protection and larger storage when the resulting load remains below the severe threshold. Prefer higher remaining durability between otherwise equivalent items.
- NPCs may dual wield if two suitable one-handed weapons are available, with the common attack/stamina rules.
- Reserve 30 arrows for a hunter and 60 for a warrior archer, including the hand stack, limited by actual carried capacity.
- NPCs/zombies automatically refill an empty arrow-hand stack from their carried reserves. Once no arrows remain, combat fallback applies.
- A fallback needing a different hand item first stows the unusable gear. If no storage placement is legal, the NPC drops that gear into a persistent loot pile before equipping the replacement or using fists; it never deletes equipment to free a hand. Players make their own equivalent inventory changes.
- Replaced items return to the stash; broken items are not erased. Returning storage-bearing gear must preserve or safely transfer its contents.
- A civilian's equipment upgrade does not change its flee-first behavior.
- A fight is over for restocking purposes after five seconds without a hostile target or enemy within 12 u.

### 7.3 Work priorities — proposed baseline

Safety/escape, immediate self-defense, necessary food, and essential restocking override ordinary work.

Unassigned work priority is: paid main-building repair, paid outer-wall repair, other paid repair, paid construction/upgrade, paid tree clearing, corpse hauling, fireside idle. Within a priority, prefer the nearest reachable eligible task. Interrupted tasks retain their actual completed work and items. Releasing a reservation on interruption does not reverse a completed pickup or create another copy of a paid order.

Assigned NPCs perform their primary role before optional hauling. An idle specialist may haul, but does not become a builder or repairer. Warriors defend or follow their current assault order before hauling. Nighttime safety restrictions apply to civilian work regardless of task priority.

Up to three unassigned workers may contribute to one construction/repair/clearing task. Shared paid orders are selected automatically under the configured priorities. Construction/clearing progress is measured in worker-seconds; repair progress is actual health restored. Progress is saved continuously and resumes after an interruption. Another eligible worker replaces an unavailable builder using the same paid order and retained progress, without another purchase. Unavailable workers do not magically complete paid orders.

### 7.4 Defense and rally assaults — proposed baseline

Warriors automatically divide between the two sides. They station near that side's outermost intact wall, falling back when it is breached. With no wall, they defend the main-building refuge.

| Setting | Proposed value |
| --- | --- |
| Rebalance interval | 20 seconds, only for warriors not in immediate combat or an assault |
| Side selection | Prefer the side with fewer stationed warriors; break ties by shorter travel |
| Rally location | 5 u inside the current outer wall, or beside the refuge if no wall |
| Assault price | 25 money from the acting player's inventory |
| Squad size | 8 warriors who can fight |
| Preferred mix | 4 melee and 4 archers from the ready armed warriors; fill shortages with other warriors who can fight, including injured ones and ones with only their fists |
| Simultaneous assaults | One per side; a squad on its way back still counts |
| Recall price | Free |
| Warrior threat-engagement distance | 15 u |
| Archer preferred firing distance | 16 u |

Paying at a side's rally point sends that side's selected squad against its next surviving portal. A shortage of ready warriors, an existing assault on that side, or no remaining portal makes the action unavailable without charging. Players can always attack a reachable portal directly.

Squads remain on their mission through nightfall; they are combatants, not exterior civilian workers. They defend themselves against nearby enemies, then attack the portal. After destroying the target, they automatically return to their camp side. They do not advance to another portal.

Players may recall the squad at its rally point. Recall does not teleport units or refund the launch fee. If another group destroys the target before arrival, the squad returns. Returning warriors resume their job, resupply when safe, and rejoin automatic side allocation.

## 8. Main building, walls, towers, and paid work

### 8.1 Progression and prices — proposed baseline

Prices in the Upgrade price column are incremental payments from the preceding tier. Rebuild prices restore the last completed tier directly. Times are worker-seconds.

| Structure / tier | Required appearance | Maximum health | Build / upgrade price | Work | Rebuild price / work |
| --- | --- | ---: | ---: | ---: | --- |
| Main 1 | Campfire and boxes | 600 | Starting structure | — | No rebuild after defeat |
| Main 2 | Wooden shelter | 1,400 | 200 | 90 | No rebuild after defeat |
| Main 3 | Metal-reinforced building with two guard towers | 3,200 | 500 | 150 | No rebuild after defeat |
| Wall 1 | Wooden | 250 | 20 | 20 | 20 / 20 |
| Wall 2 | Reinforced wood | 900 | 60 | 35 | 80 / 35 |
| Wall 3 | Metal-reinforced | 2,200 | 140 | 50 | 220 / 50 |
| Tower 1 | Wooden platform | 300 | 40 | 30 | 40 / 30 |
| Tower 2 | Reinforced wooden watchtower | 800 | 90 | 45 | 130 / 45 |
| Tower 3 | Metal-reinforced watchtower | 1,600 | 180 | 60 | 310 / 60 |

The completed main-building tier sets the maximum wall/tower tier. A paid incomplete upgrade unlocks nothing. Each main upgrade also raises fireside capacity. Stash capacity remains unlimited at every tier.

| Standalone tower tier | Built-in archers | Range | Arrow damage per archer | Firing interval per archer |
| --- | ---: | ---: | ---: | ---: |
| 1 | 1 | 20 u | 14 | 1.4 s |
| 2 | 2 | 24 u | 20 | 1.4 s |
| 3 | 3 | 28 u | 26 | 1.4 s |

Built-in archers and bows are supplied by the tower's price. They consume neither recruits nor stash equipment. They remain part of the tower, use unlimited arrows, cannot become leaders, and leave no separate inventory, corpse, or loot.

The main building's tier-3 attachments are **two level-1 attack profiles with one archer each**, not two tier-3 standalone towers. They share main-building health and cannot be destroyed, disabled, repaired, or rebuilt separately. They add two archers total.

**Proposed supporting rules:** tower archers fire independently at the nearest zombie in range, prioritizing an enemy attacking their defended structure when distances are equal. They do not attack wildlife or portals. Built-in bows have no separate durability.

### 8.2 Clearing, construction, and upgrades

Tree clearing costs money and worker time, without producing a material resource.

| Clearing group on either side | Proposed price | Proposed work |
| --- | ---: | ---: |
| First | 15 | 30 worker-seconds |
| Second | 25 | 45 worker-seconds |
| Third | 35 | 60 worker-seconds |

**Proposed supporting rules:**

- One paid work order per structure/site at a time. Concurrent player payments cannot create duplicate work or charges.
- A new/rebuilt structure supplies no wall border or tower attacks until complete.
- Its unfinished frame has 25% of the destination tier's health and can be destroyed. Valid construction/rebuild completion restores full destination-tier health instantly, included in the original price and work quantity, without extra repair time.
- During an upgrade, the completed old tier remains functional with its current health. Valid completion switches to the new tier at full maximum health, including repair of damage taken before completion, without extra price or repair time.
- If an upgrading defense is destroyed, the upgrade is lost and its previous completed tier remains available for paid rebuilding.
- Main-building upgrades follow the same full-health completion rule, but main destruction always defeats the camp. A destruction that committed before completion cannot be reversed by finishing the old order.
- Old walls remain when farther walls are completed. Buildings cannot be freely relocated or demolished for refunds in 0.1.

### 8.3 Repairs and rebuilding

Outside the explicit full-health construction/rebuild/upgrade completion rule, walls and towers require a paid repair order rather than passive health recovery. A player pays once, then unassigned workers repair to full health. Destroyed walls/towers can be rebuilt at their previous completed tier for money and work; they need not restart at tier 1.

**Main-building policy:** it also supports paid repairs while alive, using the same rules. Its destruction cannot be repaired after defeat.

**Confirmed pricing rule, configurable working values:** the repair fee is max(1, ceiling(50% of the current tier's full build valuation)), independent of missing health. Full valuation includes earlier tier investments; the starting main building contributes a valuation of 100. Main valuations at tiers 1/2/3 are 100/300/800, wall valuations 20/80/220, and tower valuations 40/130/310. Default flat repair fees are therefore main 50/150/400, walls 10/40/110, and towers 20/65/155. Each worker restores 10 health per second; the time depends on actual damage and available safe workers.

One accepted fee covers the active repair order until full health, including further damage before that order finishes. There are no automatic extra charges, funding takeovers or ongoing maintenance subscriptions. The paid order and progress survive worker replacement and the purchasing player's death/disconnection; eligible unassigned workers continue when safe. The order closes at full health, and later damage requires a new explicit purchase. Full-health and destroyed targets cannot start a repair purchase. Destruction ends the order without refund or revival. No simultaneous upgrade/repair orders are accepted. Work obeys civilian safety rules, so workers will not stand beside attacking zombies merely to keep a wall repaired.

## 9. Zombies, loot, portals, and escalating attacks

### 9.1 Required zombie roster — proposed baseline stats

Each archetype has configurable appearance, health, movement, attacks, compatible equipment, and spawn availability. All carry real inventories. Their equipment affects combat and remains on their corpse.

| Archetype | Health | Walk speed | Unarmed damage / interval | Equipped-weapon damage multiplier | Defining behavior | Weight | Wind-up | Unarmed force |
| --- | ---: | ---: | --- | ---: | --- | ---: | ---: | ---: |
| Shambler | 65 | 1.5 u/s | 8 / 1.2 s | 1.0 | Basic slow attacker | 2 | 0.45 s | 1 |
| Runner | 45 | 2.7 u/s | 6 / 0.65 s | 0.9 | Fast, fragile attacker | 1 | 0.25 s | 1 |
| Brute | 240 | 1.0 u/s | 22 / 1.6 s | 1.35 | Tough, strong attacker | 6 | 0.7 s | 5 |
| Armored | 120 | 1.3 u/s | 10 / 1.2 s | 1.0 | Guaranteed usable body armor | 3 | 0.5 s | 2 |
| Spitter | 80 | 1.2 u/s | 6 / 1.4 s | 0.85 | Natural direct-hit spit attack | 2 | 0.45 s | 1 |
| Zombie archer | 65 | 1.4 u/s | 6 / 1.1 s | 1.0 | Guaranteed usable bow and physical arrows | 2 | 0.45 s | 1 |
| Acid bloater | 180 | 1.0 u/s | 12 / 1.5 s | 1.0 | Fat silhouette; cosmetic acid splash on death | 4 | 0.6 s | 2 |

Weight, wind-up and force belong to the rules of section 17.15. The multiplier for equipped weapons also applies to the force of the weapon.

**Additional proposed defaults:** zombie stamina 100, regeneration 12 per second after the common 0.5-second action delay, unarmed stamina cost 3, unarmed reach 1.1 u, and no natural health recovery or food consumption. Weight penalties and actual item durability still apply. Bloater splash radius is 3 u and cosmetic stain lifetime 20 seconds.

Any archetype can use compatible equipped weapons, including bows. Its type name does not exempt it from physical ammunition or armor rules. The default archer loadout guarantees 24–48 arrows; an armored zombie guarantees body armor. Other random loadouts must remain legal.

**Proposed attack priorities:** use a usable melee attack at contact range; otherwise use an equipped bow with arrows; otherwise use the spitter's natural ranged attack if available; otherwise close for melee. A zombie seeks the main building, attacks obstructing defenses, and engages nearby threatening survivors or exposed standalone towers within 12 u. Towers are valid attack targets even though they do not establish a camp border. Portal defenders prioritize nearby attackers while their portal is threatened.

### 9.2 Loot generation and equipment progression

Every zombie starts with money and at least one wearable clothing item. The proposed guaranteed clothing is trousers, which also provide a legal pocket grid for money. Loot exists before death. The generation process must place all mandatory items legally before considering optional items.

**Proposed baseline — equipment quality by stage:**

| Quality | Money per zombie | Fists / club / knife / machete / bat / bow weights | Body-armor chance | Plated share of armor | Helmet chance | Backpack chance | Minimum equipment durability |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Q0 | 1–3 | 55 / 25 / 15 / 0 / 0 / 5 | 5% | 0% | 0% | 10% | 60% |
| Q1 | 2–5 | 40 / 25 / 20 / 8 / 2 / 5 | 15% | 10% | 5% | 15% | 65% |
| Q2 | 3–7 | 25 / 20 / 20 / 15 / 10 / 10 | 30% | 30% | 10% | 20% | 70% |
| Q3 | 4–9 | 20 / 15 / 15 / 20 / 15 / 15 | 45% | 60% | 20% | 25% | 80% |
| Q4 | 5–12 | 15 / 10 / 10 / 25 / 20 / 20 | 55% | 80% | 25% | 30% | 90% |

Equipment durability is chosen from the indicated minimum through 100%. Guaranteed archetype gear overrides a conflicting general weapon/armor roll. For example, an archer receives a bow rather than a fist result. Weapon damage uses the actual item and the archetype's modifier, not a separately invented loot weapon.

**Proposed optional loot:**

| Roll | Chance / quantity |
| --- | --- |
| Extra arrows | 35%; 8–20 arrows |
| Food | 25%; 1–2 food items, evenly selected from the three food types |
| Small pouch | 10%; one |
| Spare weapon | 10%; one from the current non-fist weapon pool |
| Spare armor | 5%; one from the current armor pool |
| Shirt or coat | 70%; coat chance within this roll increases 0 / 10 / 25 / 40 / 50% by quality |
| Boots | 30% |
| Cap, gloves, face covering | 10% each |
| Belt with pouches | 15% |
| Backpack type if rolled | Small at Q0–Q1; field-pack share 25 / 50 / 75% at Q2–Q4 |
| Second equipped melee weapon | 0 / 0 / 5 / 10 / 15% by quality, only with a legal one-handed primary |

Optional items are only created if they can legally fit or be equipped. Skipping an optional item for capacity must never omit guaranteed money/clothing or create an invalid inventory. A generated bow loadout receives an arrow-hand stack even on a non-archer archetype. Use 15–30 arrows for these incidental bow users.

The only continuing sources of ordinary equipment are zombie loot and purchased recruits' basic outfit. Initial stash supplies and built-in structural tower equipment are the other explicit exceptions. None of these exceptions introduces an equipment shop or crafting.

### 9.3 Separate zombie-progression configuration

Escalation changes counts, equipment, and variant mix. It does not periodically multiply the health/damage of already living zombies. Difficulty never scales with the number of connected players.

**Proposed baseline — percentages total 100 in every row:**

| Stage | Default days | Regular zombies per portal | Retaliation zombies per portal | Quality | Shambler | Runner | Brute | Armored | Spitter | Archer | Bloater |
| --- | --- | ---: | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 1–3 | 6 | 6 | Q0 | 75 | 20 | 0 | 0 | 0 | 5 | 0 |
| 1 | 4–6 | 12 | 10 | Q1 | 55 | 20 | 5 | 5 | 5 | 8 | 2 |
| 2 | 7–9 | 24 | 16 | Q2 | 35 | 20 | 12 | 10 | 8 | 10 | 5 |
| 3 | 10–12 | 40 | 24 | Q3 | 25 | 20 | 15 | 15 | 10 | 10 | 5 |
| 4 | 13 onward | 50 | 32 | Q4 | 20 | 15 | 20 | 20 | 10 | 10 | 5 |

Use the configured interval to derive stages, clamping at the last configured stage. Stage 4 continues until victory or defeat. A designer may add further stage rows without changing the rules.

### 9.4 Scheduled waves and retreat

Each surviving portal receives one regular wave on an eligible night. **Proposed timing:** start at nightfall and distribute its spawns over 90 seconds. Composition is randomized from that stage's weights. Every generated zombie has its own actual inventory.

At dawn, surviving zombies retreat toward a surviving portal. On reaching it, they leave the map with their remaining belongings. This creates no corpse or dropped loot. Future waves create new zombies, not returning survivors.

**Proposed supporting rules:**

- Prefer the nearest surviving portal on the same side, otherwise the nearest remaining portal anywhere on the map.
- A retreating zombie can defend itself or attack an obstructing defense to escape. It never teleports through camp walls.
- When all portals are gone, retreat stops; living zombies stay dangerous until killed.
- Cancel the unspawned remainder of a regular nightly wave at dawn. Living zombies are unaffected by that cancellation except for their retreat order.
- Existing corpses are never cleared at dawn.
- If a portal is destroyed during spawning, cancel its unspawned enemies; already living enemies remain.
- A daytime defensive or retaliation spawn is allowed after dawn and follows the next applicable dawn retreat, unless the portals have all been destroyed.

### 9.5 Portal health, defense, and retaliation — proposed baseline

| Portal position on either side | Health | Defensive wave size | Minimum defensive stage |
| --- | ---: | ---: | ---: |
| Nearest | 2,500 | 6 | 0 |
| Middle | 5,000 | 10 | 1 |
| Farthest | 8,000 | 14 | 2 |

Portal defense uses the higher of the current day stage and that portal's minimum defensive stage. This gives distant portals tougher defenders even if attacked early.

A damage event can trigger a defensive wave during day or night, including opening grace. **Proposed timing:** a two-second warning, ten-second spawn duration, and a 30-second cooldown between defensive triggers. Continued damage may trigger another wave after cooldown; mere proximity does not spawn one.

Destroying a portal triggers a warning to all players, then **one additional retaliation wave from every surviving portal**, even during daytime or grace. **Proposed timing:** ten-second warning, then a 60-second release duration per portal.

Retaliation does not replace a regular nightly wave. Multiple portal destructions create distinct retaliation events. Queue overlapping releases at each source portal; do not silently merge them or duplicate the originating event. A source destroyed before release cannot spawn its queued wave.

### 9.6 Population and spawning limits

The proposed active-zombie cap is 300 across regular attackers, defenders, and retaliation together. This is an active living-enemy limit, not a corpse cleanup limit.

**Proposed supporting rules:** if the cap is full, wait to release further queued enemies. Do not delete a living zombie and its possessions to free a slot. Regular queues expire at dawn; defensive/retaliation queues persist until released or their source is destroyed. At a portal, use one release sequence at a time, prioritizing its defensive response, then retaliation, then regular waves. These limits and priorities are configurable.

Spawning, queues, warnings, event identities, already-created inventories, and random progression must survive saving without repeating a wave or rerolling an existing zombie.

## 10. Multiplayer and session behavior

### 10.1 LAN hosting and joining

- One participating player hosts the run. The total limit is four connected players, including the host and any spectators.
- Support both a LAN session list and manual host-address entry.
- Show session name, host, participant count, whether it is in progress, and compatibility/join status.
- A host can start alone and accept guests later. No account or external platform service is required for LAN play.
- Windows and Linux players can share a session.
- Late joining must provide the current time, camp, portals, NPC jobs/orders, inventories, equipment appearances, corpses, exploration, and attack state.
- A late joiner takes a random eligible survivor or spectates. Joining never creates survivors, money, food, ammunition, or another starting kit.
- Gameplay waits for a joining player's world state to be ready before accepting that player's actions. Existing participants continue playing.

### 10.2 Shared authority and simultaneous actions

The host owns one authoritative run. All participants must observe consistent outcomes for item ownership, damage, money, recruitment, job changes, building payments, succession, and victory/defeat.

All players have equal camp-management permissions. Only the host controls session-wide saving, loading, and closing. Guests cannot replace host balance settings.

Concurrent actions must resolve against current shared state. Examples include two players buying the last fireside place, taking the last bow, selecting the same successor, selling food an NPC wants, and paying for the same upgrade. Exactly the successful actions take effect and pay; unsuccessful actions receive an explanation and corrected state.

**Proposed baseline:** connection-loss detection after ten seconds without a response; in-progress join timeout after 30 seconds. These are configurable session values. A late-join snapshot cannot roll the world backward or cause existing participants to replay events.

### 10.3 Leaving, reconnecting, and hosting loss

A departing or disconnected guest's survivor returns to NPC control with all belongings and its remembered role. Its crown disappears. The character stays in the world and remains vulnerable.

Reconnecting restores the same survivor if alive and not controlled by someone else. Otherwise, use normal random succession/spectating. Do not steal a controlled survivor or resurrect a dead one.

**Proposed supporting rule:** maintain a stable local player identity separate from display name, so reconnecting to the same saved run can recognize the player without a platform account. A remembered unassigned role follows the temporary fireside-overflow rule.

Host departure or connection loss ends the session for everyone. There is no host migration. Normal host exit saves before closing; an unexpected loss can only recover from the last successful save. Other participants are informed clearly and returned to the menu.

### 10.4 Replaceable multiplayer-service boundary

LAN-specific discovery, hosting/joining, connection lifecycle, address handling, and player identity must be separate from gameplay rules.

Future Steam/Epic services must be able to supply discovery/invitations, identities, and connections while preserving the same camp ownership, transactions, inventories, succession, save behavior, and combat. Gameplay items and saves must not depend on a platform-specific account identifier as their only identity.

Version 0.1 must demonstrate this separation in its verification: gameplay must not directly depend on LAN addresses or a particular discovery service. This specification does not prescribe interfaces, protocols, libraries, or engine facilities. Platform matchmaking, cross-platform account linking, and platform publication are future work.

## 11. Saving, loading, and configuration changes

### 11.1 Saving contract

The host may save manually at any active-game time. Autosave at dawn and on normal session exit. Support multiple named saved runs and selecting a save to resume.

Saving occurs while play continues and records a coherent state. It must not heal characters, restore wear, refill inventories, complete paid work, change portals, reroll loot, or pause combat.

**Required saved state:**

- Run identity, map content version, day, phase progress, recorded victory/defeat, and exploration.
- Characters, health/stamina, living/dead state, equipment, complete nested inventories, quantities, durability, and legacy layouts.
- Stash pages, ground loot, corpses, and empty-container cleanup progress.
- Buildings, last completed tiers, damage, paid work, cleared trees, and camp boundaries.
- Roles, equipment waiting, task progress, cargo, rally assignments, squads, and recall/return orders.
- Portals, warnings, spawned counts, wave queues, daily-event completion, and randomness needed to avoid rerolling existing events.
- Plant stock, wildlife, and that day's refill/spawn status.
- Player identities and previous-survivor associations needed for reconnection.
- Relevant accepted commitments and compatibility information.

**Proposed retention:** unlimited manual saves while storage permits, plus the latest three autosaves per run. Distinct runs cannot accidentally overwrite each other. A failed save preserves the last valid save and gives the host a clear error. A normal exit with a save error offers retry, return to play, or explicitly leave without saving the latest progress.

A defeated or victorious exit may save that terminal/continued state; earlier retained saves remain selectable. A crash does not promise an impossible last-moment autosave.

### 11.2 Applying changed host settings

Current host configuration applies on new-run start and on loading existing saves. It does not live-reload during a running session. Guests use the host's effective settings.

**Proposed supporting rules:**

- Recalculate character/item behavior from current definitions; clamp current health, stamina, and durability if a new maximum is lower. Raising a maximum does not automatically heal or repair.
- Preserve inventory ownership and legacy placement under section 5.6.
- Keep the saved phase and fractional phase progress when day/night durations change. Loading is not itself a dawn event.
- Recalculate the escalation stage from the saved day and current interval/stage table. Future generated waves use the new progression.
- Preserve already accepted payments, already generated items, paid work completed, and pending wave commitments. Do not charge again, refund price differences automatically, or reroll an existing event.
- Current worker speeds and future purchase prices apply normally. Already purchased construction/clearing retains its remaining work quantity; an already-paid repair retains its full-health target without another fee, including after a maximum-health setting changes.
- If a new population cap is below the saved population, keep existing characters and block further purchases/spawns as appropriate until below the cap.
- Unknown required definitions or corrupt data produce actionable errors and keep the original save intact.
- Compatibility checks distinguish valid balance changes from missing required content. Joining with incompatible gameplay/content must fail clearly before granting control.

## 12. Designer configuration

### 12.1 Editing workflow

Use separate, documented configuration files. There is no in-game balance editor. This document defines their logical responsibilities without choosing a storage format.

Every designer-tunable value must come from configuration, including all numbers in the proposed baseline tables. Changing balance must not require editing gameplay behavior. Content rosters, references, prices, stage weights, item grids, and map/site positions must also be editable data.

The fixed 0.1 feature contract—such as cooperative play, the supported four-player limit, no item duplication, and no self-containing bags—is distinct from balance. Configuration must not silently enable unsupported features or invalidate ownership rules.

### 12.2 Required configuration domains

| Separate domain | Required editable content |
| --- | --- |
| Run setup | Starting survivors/outfit/stash; total population caps; default map; initial day and phase |
| Time | Day/night duration; grace count; phase-boundary behavior parameters |
| Survivors | Health/stamina, movement/jump, action costs, recovery, safety distances, load thresholds/curves |
| Items | All 24 baseline definitions, labels, weights, footprints, stacks, rotation, storage, compatibility, appearance references |
| Combat | Weapons, unarmed attacks, projectiles, damage modifiers, armor, durability use, melee contact limits |
| Inventory | Stash pages, nested-container limit, quick slots, interaction distances, corpse/loot cleanup |
| Recruitment and jobs | Prices, tiered fireside limits, role needs, equipment preference, reserves, priorities, work/decision timing |
| Food and wildlife | Recovery/sale values, plant yields, harvesting, daily wildlife, prey attributes, corpse contents |
| Map | Terrain layout, sites, trees, plants, wildlife zones, portals, boundaries, minimap reveal |
| Structures | Tier appearance/health, prices, work, repair valuations, prerequisites, rebuild behavior parameters |
| Towers | Per-tier archer count/range/damage/interval, target preferences, main-building attachment profiles |
| Zombie archetypes | All seven variants, attributes, attacks, equipment compatibility, visuals, cosmetic splash |
| Zombie loot | Guarantees, optional rolls, quality equipment pools, durability, quantities, containers |
| Zombie progression | **Its own separate file:** interval, stages, regular/retaliation counts, variant weights, quality progression |
| Portals and assaults | Health, defender profiles, defender delay, cooldowns, spawn durations, squad size/mix, prices, recall parameters |
| Sessions and saves | Participant limit within supported scope, time until a connection counts as lost, time to join, kept autosaves, save at dawn, ranges of the run settings |
| Presentation | Width and smoothing of the view, largest number of sounds at one time and of one effect. Default volumes and buttons stand in the file of the local preferences |
| Translation catalog | English names, descriptions, menus, prompts, warnings, errors, and outcomes; future locale entries |

Related domains may refer to stable content identifiers. Zombie progression must remain independently editable from zombie base stats and unrelated settings.

### 12.3 Documentation and validation

Each field must have a name, purpose, unit, default, valid range/choices, and relevant relationships. Each item/role/archetype needs a stable identifier and readable label. The shipped configuration must contain a complete working baseline, not missing entries that rely on hidden balance constants.

Validate before starting/loading:

- Positive durations, valid probabilities, coherent stage ordering, and nonempty weighted selections.
- Positive guaranteed zombie money and at least one valid wearable clothing item.
- Valid item references, legal slots/loadouts, stack limits, rotations, and storage dimensions.
- A stash page able to accept every supported outer item footprint.
- Main-tier restrictions, strictly increasing default fireside capacities, and the agreed tower guard counts.
- Valid map paths/sites and six authored portal locations.
- Sound, image, and translation references for required content.
- Population limits and queue settings that do not require deletion of existing saved belongings.

Report the file, field, offending value, and reason for invalid configuration. Do not silently replace it with a hardcoded balance value. A valid configuration with an old incompatible layout uses the legacy-load policy; that condition is not treated as invalid configuration.

Local display, audio, and key-binding preferences are player settings. They do not override shared host balance.

## 13. Interface, controls, art, sound, and translation

### 13.1 Required screens and feedback

| Surface | Required information and actions |
| --- | --- |
| Main menu | New solo/hosted run, LAN list, manual joining, load saved run, settings, controls, exit |
| Run settings and hosting | Run name, the six values with their ranges, start, errors with file, field, value and reason. The LAN list shows session name, host, participants, capacity and compatibility |
| HUD | Health, stamina, carried money, weight state, selected/held equipment, arrow count, quick slots, day, daylight or night, stage, warnings |
| Main-building people menu | Buy survivor, fireside/total population limits, role counts, individual role assignment, equipment-waiting and activity status |
| Food-sale menu | Stash food quantities, selected sale amount, unit/total price, resulting stash money |
| Inventory | Character silhouette/slots, both hands, grids, rotation/splitting, weight, durability, containers, quick-slot assignment |
| Shared stash | Character and stash views, page controls, filter, quick transfer, exact current shared contents |
| Nearby NPC / corpse / loot pile | Clear owner/target, immediate contents, permitted transfers, equipped gear, distance/access feedback |
| Construction site / structure | Tier, health, requirements, price, repair quote, paid work progress, waiting/danger reason |
| Rally point | One nearby action for its side: stationed and ready counts, planned mix, next known portal, carried-money price; Send, Recall squad, or Returning with the number still on the way; the reason when Send is unavailable |
| Minimap | Fixed frame of the whole map: explored terrain, known portals, defenses, teammates, current position; expanded map with the same discoveries |
| Spectator | Respawn button enabled after the post-death delay, queued-request status, Previous/Next and teammate selector, automatic completion of a pending request when eligible |
| Save/load | Run name, day, result/status, save time, manual/autosave identity, compatibility/error feedback |
| Victory / defeat | Victory card over the live world and any open panel: outcome, remaining danger, Continue and Main menu. Defeat screen: day, every cause that applies, an earlier victory, load/new-run/menu choices |

**Proposed supporting rules:** interface panels capture their mouse clicks so moving an item cannot fire a weapon or buy something behind the panel. Escape closes the current panel before opening the in-run menu. External inventory access closes when the target is no longer in range or valid. Closing a panel never drops a pending drag. Damage, approaching night, and disconnection have visible feedback even when a panel is open.

Spectators cannot buy, move items, assign jobs, or deal damage without a controlled survivor. They may follow living teammates and view shared map/status information, without revealing unexplored territory.

### 13.2 Proposed default controls

All gameplay bindings must be remappable and saved locally. Rebinding cannot make an essential action permanently inaccessible; provide reset-to-default.

| Action | Default |
| --- | --- |
| Move | A / D or left / right arrows |
| Sprint | Hold Shift |
| Jump | Space |
| Right hand: strike, or draw and fire the bow | Left mouse button |
| Left hand: strike, or draw and fire the bow | Right mouse button |
| Heavy blow of a hand | Hold Ctrl, then press the button of the hand |
| Shove | F |
| Cancel shot | Q |
| Aim bow | Mouse position |
| Interact with nearby target | E |
| Own inventory | I |
| Rotate a dragged item | R |
| Quick transfer between open inventories | Ctrl + click |
| Split a stack | Shift + drag, then choose quantity |
| Use quick-slot food | 1–4 |
| Expand/minimize map view | M |
| Close panel / in-run menu | Escape |

When several targets overlap, show a short target selector rather than silently interacting with an unrelated NPC or structure. Dropping an item requires an explicit drop action/confirmed world-drop target; releasing a drag outside a grid is not destructive.

**Proposed presentation settings:** windowed/fullscreen mode, display resolution, UI scale from 80–150%, independent master/effects/ambience volume, and remappable bindings. Two switches, for blood and for the hit pause with the camera kick, are on by default and saved locally (section 17.15). Support a readable layout at 1280×720 and at the 1920×1080 target. The default camera shows 80 u horizontally at 16:9, follows with 0.15-second smoothing, and stays inside map bounds; these are presentation configuration values. No graphics option may remove gameplay-relevant equipment information.

### 13.3 Art and animation completeness

Use the supplied references for pixel-art materials, proportions, palette, and atmosphere. The written progression takes precedence over their exact silhouettes.

Required finished content:

- A coherent handcrafted environment with readable foreground, ground, background, day/night lighting, and boundaries.
- Three main-building appearances: campfire/boxes, wooden shelter, metal-reinforced building with two separate attached guard towers.
- Three wall tiers and three standalone tower tiers, including construction, damage, and destroyed-site states.
- Portals with visible damage, defense/retaliation warning, destruction, and permanently destroyed states.
- Visually distinct silhouettes for all seven zombie types, including the fat bloater.
- Survivor and zombie equipment presentation for every applicable slot and all required items.
- Character idle, walking, sprinting where used, jumping/landing where used, melee, bow firing, hit reaction, and death states. Section 17.15 adds the wind-up, the heavy blow, the shove, the stumble, the fall, the rise and the signs of wounds.
- NPC gathering, building/repairing, carrying, and relevant work feedback; tower firing; spitting and cosmetic bloater death effects.
- Rabbit and deer idle/movement/flee/hit/death presentation.
- A readable icon for every inventory definition, with stack, rotation, durability, and legacy-layout feedback.
- A leadership crown with player identification using both color and number/name. It must not hide actual equipment status.
- Corpse and loot-pile interactions that remain readable when many bodies overlap.

Reused assets are permitted. Placeholder or missing visuals that obscure a required mechanic do not meet completion. Animation layers must work with one-handed pairs, bows/arrows, clothing, armor, and bags across the supported character shapes. Cosmetic effects cannot hide essential targets or delete their loot.

### 13.4 Sound

Required coverage includes footsteps, melee swings/impacts, bow shots/impacts, spit, zombie attack/death cues, player damage/death, construction/repair, tree clearing, recruitment/payment, inventory actions, food use/sale, nightfall, retaliation, portal destruction, victory/defeat, and environmental ambience.

**Proposed baseline:** master/effects/ambience default to 80/80/60%. Limit repeated crowd sounds to 24 concurrent gameplay sounds, prioritizing nearby damage, attacks, and warnings; limit each repeated effect to four overlapping instances. Ambient loops must transition cleanly between day/night.

Music, voice acting, and a narrated tutorial are not required. Critical warnings must also be visible; muted audio must not conceal the start of retaliation or a connection failure.

### 13.5 Translation readiness

Ship all required text in English. Provide translation entries for UI, item/role/archetype names, descriptions, controls, warnings, errors, save/session messages, and outcomes. Translation must not require changing gameplay rules.

Do not embed text necessary for play solely into artwork. Layouts must accommodate longer replacement strings through wrapping, expansion, or scrolling. Verify this using temporary expanded text during testing; shipping a second translated language is not required.

## 14. Definition of a finished 0.1 release

Version 0.1 is finished only when all mandatory systems in this document work together and the acceptance scenarios below pass. A feature's menu, placeholder, isolated demonstration, or configuration entry alone is insufficient.

### 14.1 Release gates

1. **Complete loop:** a fresh solo run and a fresh four-player LAN run can reach victory without development commands, manually injected items, unfinished mandatory steps, or intervention in saved data.
2. **Content complete:** the one map, six portals, seven zombie types, four assigned NPC roles, three main/wall/tower tiers, two wildlife types, 24 baseline item definitions, equipment appearances, interface, and required sound exist.
3. **Outcomes complete:** succession, spectating, both defeat conditions, victory, continued play with remaining enemies, menu exit, and restarting/loading all work.
4. **Multiplayer complete:** Windows/Linux cross-play, discovery, manual joining, late joining, reconnecting, shared actions, and host loss behave as specified for up to four players.
5. **Persistence complete:** manual/dawn/exit saves, multiple runs, full item/corpse/work/wave state, host configuration changes, and legacy inventory extraction work without duplication or silent loss.
6. **Designer-ready:** the baseline is in documented configuration files, including separate zombie progression. Every listed balance domain is editable without changing gameplay rules.
7. **Usable presentation:** no required interaction lacks readable feedback; no equipped item category is invisible; no known incomplete placeholder blocks understanding or play. No tutorial or music is required.
8. **Performance demonstrated:** pass the reference-PC test below with required simulation and equipment visuals enabled.
9. **Stability demonstrated:** no known reproducible crash, save corruption, item/money duplication, persistent multiplayer disagreement, or progression-blocking defect remains in the acceptance scenarios.
10. **Runnable delivery:** the released game can be started on the documented tested Windows and Linux systems without a development environment. Record the tested operating-system versions and Linux distribution.
11. **Default pacing evaluated:** record successful playthrough durations and days, including solo and four-player play. Adjust the proposed balance until representative successful runs support the intended approximately 2–3-hour, 8–12-day experience.

The values in this document are a starting hypothesis. Actual playtests must establish the default economy, ammunition supply, durability pressure, attack difficulty, and completion pacing; the specification itself does not claim these are already proven.

### 14.2 Performance and endurance procedure — proposed supporting rule

Use the creator's PC as the reference machine. Record its CPU, graphics hardware, memory, operating system, resolution, settings, and game/content configuration with the results. No hardware model or completed benchmark is assumed by this document.

Test a four-player session at 1920×1080 with approximately 100 recruited survivors and 300 active zombies. Include a dense battlefront, full visible equipment, working NPCs, nested inventories, shared-stash use, and existing corpses.

**Proposed measurable pass condition:** at least 30 displayed FPS in 95% of one-second samples across a ten-minute representative stress scenario, with no sustained period below 30 FPS longer than five seconds. Record any save/join spikes separately; active play must not freeze for longer than 0.5 seconds during those operations. Do not obtain a pass by turning off required AI, inventory state, equipment visuals, or combat.

For an endurance run, play at least one three-hour saved/resumed session with recurring battles and at least 200 nonempty corpses or loot piles represented over its course. Existing belongings must remain accessible, and the session must not develop a progression block or inconsistent inventories. Intended persistent loot growth is not a reason to delete nonempty corpses.

The reference-PC performance target is separate from verifying that the game functions on both supported operating systems.

### 14.3 Observable acceptance scenarios

| ID | Setup / action | Required result |
| --- | --- | --- |
| A-01 | Start fresh solo and four-player runs | Eight total survivors in either case; one per starting player; correct basic outfits, shared stash, day 1, and six portals; no multiplied starting kit |
| A-02 | Play through first night, then night 2 | First scheduled waves are absent; night 2 receives one wave at the nearest surviving portal of each side; provoked spawns remain possible during grace |
| A-03 | Advance through days 3→4, 6→7, and 9→10 | One stage change at each configured boundary; counts, equipment, and variant mix follow the separate progression file |
| A-04 | Kill a controlled survivor while replacements exist, then request Respawn after enablement | Corpse keeps actual belongings; only after the request does exactly one random eligible survivor receive control/crown; its health, gear, and location are preserved |
| A-05 | Have two leaders die together with only one successor, then request Respawn after enablement | Only one request receives that survivor; the other queues and can follow teammates; no transfer before confirmation, shared control, duplicate body, or duplicated inventory |
| A-06 | Queue a valid Respawn request and spectate while a teammate buys a recruit | Eligible requested player gains control under request order; purchase and character creation occur only once |
| A-07 | Destroy main building; separately kill every eligible camp survivor | Each independently defeats the camp; remaining money or purchase capacity cannot prevent defeat |
| A-08 | Destroy the final portal while zombies remain | Immediate victory card that warns of the remaining zombies; continued play preserves enemies and loot; survivors do not retreat at later dawns |
| A-09 | Trigger victory and defeat together; separately lose camp after victory | Apply the documented simultaneous-result rule; a previously recorded victory is not erased by a later continuation loss |
| A-10 | Fill fireside capacity, assign a job, buy, and upgrade main building | Full capacity blocks buying without charge; assignment frees a place; completed upgrade raises capacity; pending upgrade does not |
| A-11 | Buy a recruit and inspect its belongings | It appears at the fire with only the basic clothing/pockets; no money, food, armor, ammunition, or weapon is created |
| A-12 | Assign all four roles with and without essential equipment | Roles perform their jobs; missing essentials cause visible waiting; unassigned workers alone perform paid construction/repair |
| A-13 | Manually equip an NPC, then provide better suitable stash gear | Safe NPC visits the stash and upgrades; old gear and pocket/container contents remain real; danger delays discretionary upgrades |
| A-14 | Exhaust NPC arrows or break its weapon during combat | It uses carried reserves, a usable fallback, or fists as appropriate, then restocks safely; no infinite ammo or broken-weapon damage |
| A-15 | Threaten daytime civilians and block/unblock escape | They abandon work and flee, fight only if trapped, resume escape when possible, and preserve their cargo |
| A-16 | Enter night while exterior work is underway | Civilians retreat; safe interior work can continue; assault warriors keep their combat order |
| A-17 | Clear trees and build farther walls | Payment and worker time are required; marked sites unlock; borders advance; inner walls stay; no wood resource is produced |
| A-18 | Upgrade main building, walls, and towers through all tiers | Correct visuals, health, prerequisites, fireside limits, and 1/2/3 standalone archers; old tier remains functional during upgrades and valid completion restores full new-tier health |
| A-19 | Complete main tier 3 and attack its attachments | Two attached one-archer level-1 attack profiles exist; they share main health and cannot be separately destroyed |
| A-20 | Damage, pay to repair, then destroy/rebuild a defense | One fixed fee repairs to full health including damage during the active order; later damage after closure needs a new purchase; destroyed defense rebuilds at its previous tier and completes at full health |
| A-21 | Destroy a tower | Built-in guards/bows disappear with the structure and leave no character corpse, inventory, transferable bow, or population change |
| A-22 | Rotate/split/stack/equip, use quick slots, and move filled nested bags | Legal operations preserve identity, state, contents, and exact weight; illegal fit, cycles, over-depth placements, and hand combinations fail safely |
| A-23 | Cross load thresholds and wear equipment to zero | Movement/stamina penalties apply; walking remains possible; severe load prevents sprint/jump; broken weapons/armor are unusable and cannot be repaired |
| A-24 | Open corpse, NPC, and stash inventories during an attack | Contents appear immediately; valid transfers are immediate; the world continues; panel clicks do not attack or trigger background purchases |
| A-25 | Fill existing stash pages and deliver more cargo | Additional pages accept all valid cargo; aggregate capacity does not block NPC deliveries or food-sale proceeds |
| A-26 | Kill a loaded survivor/zombie and a carrier mid-delivery | Corpses contain only actual remaining possessions; spent ammo stays spent; collected cargo is on the carrier's new body, not duplicated at its source |
| A-27 | Leave a corpse nonempty beyond cleanup time, then empty/repopulate it | Nonempty corpse persists; empty timer starts only when empty and cancels if an item is added |
| A-28 | Have players/NPCs compete for one item, food stack, upgrade, or fireside place | Only valid successful actions commit and charge; all participants converge on identical ownership and state |
| A-29 | Sell stash food while NPCs withdraw/eat, with no carried cash | Only actual stash food is sold; proceeds remain in stash; purchases still require explicit cash withdrawal |
| A-30 | Harvest/hunt across dawn and save/load near the transition | Correct finite food/meat; one refill/batch per day; no duplicated daily events or disappearing leftover animals |
| A-31 | Fire character/tower arrows through allies, walls, and enemies | Friendly arrows pass allies/defenses; enemy arrows damage blocking defenses; character arrows are consumed and none are recoverable |
| A-32 | Use all seven zombie types with equipped gear | Distinct behavior/stats and actual weapon/armor effects; spit hits one target; bloater splash causes no gameplay effect; all required loot persists |
| A-33 | Try to pass an active portal, then destroy it | Survivors cannot bypass it by jumping; zombies can pass; destruction permanently opens the route |
| A-34 | Damage a portal by day and destroy it during grace | Defenders can spawn from the damaged portal after a silent delay; the nearest surviving portal of each side gets an extra retaliation wave at once, without a warning; regular waves are not replaced |
| A-35 | Destroy portals during pending waves, release waves with more than 300 living zombies, and reach dawn | Correct cancellations/queues and retreat; no spawning from destroyed portals, no duplicate event, no wave that waits because of the number of living zombies, and no deletion of living enemies |
| A-36 | Follow a dawn retreater into a living portal | It leaves with remaining belongings and creates no loot; later waves create new zombies; nearby old corpses remain |
| A-37 | Launch/recall an assault; destroy its target before arrival in another test | Correct payment, side, squad, and target; recall/success/obsolete target return survivors without teleporting or automatically targeting another portal; the side takes no new order until the squad is back |
| A-38 | Join via discovery and manual address on mixed Windows/Linux machines | Both routes work; four participants are supported; incompatible content is explained before control; late state matches the host |
| A-39 | Disconnect/reconnect a guest, including after its former survivor dies/is controlled | Survivor becomes an NPC with gear; reconnect restores it only if available, otherwise normal succession/spectating; no stolen control |
| A-40 | Close host normally; separately lose its connection unexpectedly | Everyone exits the session; normal exit saves; unexpected loss uses the last successful save; there is no host transfer |
| A-41 | Save/resume mid-battle with worn gear, nested bags, work, corpses, wave ready times, and queues | All relevant state continues without healing, rerolls, double payments, repeated waves, or lost belongings |
| A-42 | Change values in the files, then load a run with guests who have other files | The stored values of the run govern the session and all guests agree; a new run uses the changed files; nothing reloads during a session |
| A-43 | Load a save of an older format with a layout that does not fit any more, and extract items | Old layout remains visible/removable; new placements use current rules; no forced stash transfer, deletion, or rejection solely for layout incompatibility |
| A-44 | Load with an unknown required item or interrupt a save | Actionable error and preserved prior save; no silent item substitution or corrupted replacement of the last good save |
| A-45 | Explore separately, succeed to another character, save, and late join | Independent cameras work; shared explored map and known portal/defense state remain consistent |
| A-46 | Rebind controls, mute sound, and substitute longer catalog text | Essential actions remain usable; critical warnings, which do not include retaliation, remain visible; translations do not require gameplay changes or obscure controls |
| A-47 | Run complete solo/four-player campaigns and the reference performance/endurance tests | Pass the release gates, record observed pacing and hardware/results, and retain full required systems throughout |

## 15. Supplied references and inspected material

### 15.1 Recovered Kingdom Two Crowns material

Reference root: D:/Work/Games/KindomCrown/recovered.

The supplied recovered source and exported configuration were inspected for wall/tower behavior, main-building progression, camp borders, worker jobs, recruitment, paid work, portals, time-of-day progression, attack direction, and multiplayer joining/state handling.

Inspected areas included Wall, Tower, GuardSlot, Castle, Kingdom, Peasant, BeggarCamp, PayableUpgrade, WorkableBuilding, JobPriorities, Portal, Day, Director, TimesOfDay, and the network connection/router/session code, alongside exported resource/configuration catalogs.

| Observed reference pattern | How this specification uses it |
| --- | --- |
| Outer versus intact defensive borders | Explicit expansion, breach, fallback, and safe-work rules |
| Paid upgrades completed by workers | Separate payment, worker progress, prerequisites, and completed-tier effects |
| Relative job priorities | Configurable work ordering and civilian safety |
| Tower guard slots | Structural 1/2/3 guards instead of ordinary recruited archers |
| Portal defenses and attack scheduling | Explicit defensive/retaliation rules; permanently destroyed portals |
| Daily content and time transitions | Configured cycle, daily events, waves, and stage boundaries |
| Joining and catch-up behavior with two-player assumptions | A consistent four-player requirement; no inherited two-player limit |
| Exported building costs and prerequisites | Reference structure only; this game's proposed prices are independently specified |

The original game was not run as part of this inspection, so these are source observations rather than runtime verification. The exported asset inventory/catalog is not evidence of a Tarkov-style gameplay inventory.

The creator has authorized reuse of the supplied source/assets. Specific assets have not been copied or selected by this specification. This document's rules take precedence over incompatible reference behavior, including recruitment, tower guards, inventory, player count, portal rebuilding, and outcomes.

### 15.2 Visual references

- [Base reference tier 1](../../src/godot-game/references/bases/main-base-tier-1.png): wooden-building style and materials.
- [Base reference tier 2](../../src/godot-game/references/bases/main-base-tier-2.png): reinforced wood and lookout detail.
- [Base reference tier 3](../../src/godot-game/references/bases/main-base-tier-3.png): metal reinforcement and defensive-building atmosphere.
- [Zombie reference](../../src/godot-game/references/zombie/zombie-idle-original-size.png): muted green skin, torn clothing, and side-view pixel-art treatment.

These images were inspected visually. The base images are style references, not the required silhouettes: the specified tier 1 is campfire/boxes, and tier 3 must have two attached towers. Existing zombie animation sheets/strips are possible asset sources, but their timing and production readiness have not been verified here.

## 16. Proposed supporting decisions and balance review

The creator explicitly selected the major gameplay, inventory, recruitment, multiplayer, saving, configuration, platform, and presentation rules. To make the specification usable without leaving routine behavior undefined, the following supporting decisions are **proposals**:

- The map coordinates, exact site/plant/prey counts, distance unit, and shared NPC-assisted exploration.
- Exact item roster, pocket/container layouts, all unconfirmed numerical values, starting stash quantities, and equal starting supply across player counts.
- Health/stamina action delays, armor calculation, dual-attack timing, melee contact limits, and non-wearing ordinary clothes/storage items.
- Fireside counting during temporary control transitions, total population cap, role prices, equipment ranking, and worker/hauling priorities.
- Unconfirmed safe-border details, construction-frame damageability, no cancellation/refunds and repair valuation defaults. The 2026-11-17 exterior-work, full-health completion and flat-fee-to-full repair rules are confirmed creator amendments rather than unselected proposals.
- Squad readiness/mix, one simultaneous assault per side, free recall, and return/rebalancing details.
- Exact escalation boundary convention, stage/loot tables, portal health/defender profiles, warning/release durations, caps, and queue handling.
- Simultaneous victory/defeat precedence, remembered roles, spectator order, and post-victory outcome recording.
- Legacy-layout presentation/extraction details, save retention, compatibility handling, and treatment of already accepted commitments after balance edits.
- Force, weight and wind-up times, the numbers of pushes, staggers, falls, heavy blows and shoves, and the strength of the fight effects (section 17.15).
- Default controls, interface settings, sound limits, and the precise performance/endurance sampling procedure.

These proposals do not add an engine requirement or a development deadline. They are explicit starting decisions for implementation and playtesting, not statements that the creator separately approved every number or that a playable balance has already been measured.

**Primary balance checks:** the opening supply must support a viable camp; food and zombie money must fund growth without removing tradeoffs; arrows and equipment durability must create replacement demand without unavoidable ammunition starvation; expanding and destroying portals must reduce ordinary attack sources while retaliation remains threatening; both solo and four-player play must support the intended run length at the same configured difficulty.

Changing a proposed value should update its configuration and this baseline record. Changing a confirmed feature or exclusion is a scope change and should be recorded explicitly rather than silently inherited from a reference game.

## 17. Amendments

Dated changes to the text above. An amendment replaces the sentences it names; those sentences stay in place because the configuration documents quote their sections.

### 17.1 Skeletal vector characters and a closer camera (2026-12-19, quick 261219-m5e)

Requested by the creator. It changes how characters look and how close the camera is. It changes no gameplay rule.

- **Characters.** The survivor and the seven zombie archetypes are drawn as detailed vector figures in a realistic style and animated by a skeleton with blended, interpolated motion. This replaces "pixel-art" for characters in the Presentation row of section 1 and in section 13.3. The current figures are generated placeholders; hand-drawn art replaces them later on the same skeleton contract.
- **Other art.** Buildings, the map, wildlife, effects, item icons and the interface keep their pixel art.
- **Camera.** The default camera shows 32 u horizontally at 16:9. This replaces "80 u" in section 13.2. Smoothing and map bounds are unchanged. The `camera.horizontalUnits` value of the presentation configuration holds this value since phase 9.
- **Unchanged.** Visible equipped clothing, armor and weapons on every body, logical left and right hands on either facing, the bow's aim range, attack and release moments, corpses that keep their remaining equipment, and the crown rules.

### 17.2 Arrows leave from bow height (2026-12-20, quick 261220-r7k)

Requested by the creator. Characters are now drawn 2 u tall, so an arrow that started at the feet visibly left from the ground below the bow. This amendment adds supporting rules to section 4.2; it replaces no sentence there.

- **Release point.** A survivor's or zombie's arrow starts 1.6 u above its feet, at the shoulder where the bow arm turns. Every body uses the same height. A jumping archer releases 1.6 u above its feet in the air. The arrow still flies in a straight line toward the aim point, and the drawn bow points along that line.
- **Arrow hit box.** For arrows, a survivor or zombie is a box 0.5 u wide and 2 u tall that stands on its feet: the height of the drawn body. A level shot at shoulder height therefore hits a standing target, and a shot that passes above 2 u misses. Before this amendment the box was 1 u tall.
- **NPC aim.** A defending NPC aims at the middle of the target's body, 1 u above the target's feet, so its arrow flies close to level.
- **Unchanged.** Tower and main-building archers release from their own mounts and aim as before. Hunters aim at the middle of the animal. An animal's arrow box stays 1 u tall, and a defense's box stays 2.5 u tall. Arrow speed, lifetime, damage, melee reach and every other combat value are unchanged.

### 17.3 Realistic world proportions (2026-12-21, quick 261221-lln)

Requested by the creator. The camp art was sized for the earlier smaller characters, so next to the 2 u characters of 17.1 the main building's door stood about 4 m tall and its chest was taller than a survivor. This amendment changes how big world objects are drawn, the size of an animal's arrow box and the point where a camp archer's arrow starts. It changes no other gameplay rule.

- **Reference.** The character is unchanged: 2 u standing for an adult of about 1.75 m, so 1 u is about 0.875 m. Other world objects are drawn at real size, at most about 1.2 times real size for side-view readability. An object within about 10 % of its real size keeps its size.
- **Main building.** The tier 2 and tier 3 hall, its rubble and the main building's construction frames are drawn at half their former size: the hall is about 8 u wide and 3.9 u tall, with a door about 2.25 u (2 m) tall, and it stands on the ground line. The chest, the crates and the campfire are drawn separately at 0.35 of their former size; the chest is about 0.8 u wide and 0.75 u tall and stands inside the 4 u stash reach. When a tier 1 main building is destroyed, the rubble of its crates is drawn at that size where the crates stood. The plain placeholder building shown where no main building is drawn matches the hall's size.
- **Camp archers.** Camp archers are drawn at 0.75 of their former size, about 2 u tall. On a tier 3 main building each archer stands on a watch platform of the tower tier its mount uses, at its unchanged post. A tower or main-building archer's arrow now starts at its drawn bow: 1.03 u above the archer's feet and 1.125 u ahead of the archer toward the target, instead of 1.375 u and 1.5 u. This replaces "release from their own mounts ... as before" in 17.2 for that offset only; posts, aim, range, targets, damage and timing are unchanged.
- **Clearings, plants and wildlife.** Stumps are drawn at half size, berry bushes at 0.625, rabbits and their carcasses at 0.25, and deer and their carcasses at 0.625 of their former size. Trees, fruit trees, walls, towers, site markers, the scaffold and portals keep their size.
- **Animal arrow boxes.** A rabbit's arrow box is 0.4 u wide and 0.4 u tall, and a deer's is 2 u wide and 1.5 u tall, each centred on the animal and standing on the ground. This replaces "An animal's arrow box stays 1 u tall" in 17.2. Hunters still aim at the middle of the box. Both boxes stay below the 1.6 u character release height, so a level shot flies over an animal. A shot that descends through a box still strikes the animal: a defending NPC's arrow, aimed 1 u above its target's feet, can strike a deer it passes on the way to a zombie.
- **Unchanged.** Characters, held items and arrows, site positions, guard posts, interaction radii, the stash reach, wall, tower and portal collision, and the camera.

### 17.4 Readable item icons, a full starting stash and character archers (2026-12-21, quick 261221-xc4)

Requested by the creator.

- **Item icons.** Every inventory icon is a vector drawing that shows the item as characters wear or hold it, in the same shapes and colors. This replaces "item icons ... keep their pixel art" in 17.1 for item icons. The icon has the shape of the item's inventory footprint.
- **Starting stash.** The initial stash holds at least five of every item definition and 2,000 money. The table in section 2.1 has the current quantities. The stash is still identical for 1–4 players, and purchased recruits still do not replenish it. Camp survivors equip themselves from it under the unchanged rules, so they can take its armor, weapons and bags.
- **Money stack.** Money stacks to 500 instead of 100. The table in section 5.3 has the current value. Other stack limits are unchanged.
- **Camp archers.** Tower and main-building archers are drawn as survivors: the same body and motion, in a coat, a cap, trousers and boots, with a bow. This replaces the drawn size of camp archers in 17.3. They are still structural components without an inventory, and they leave no corpse or loot.
- **Archer release point.** A camp archer's arrow starts 1.6 u above the archer's feet at the archer's position, like the arrow of every other character (17.2). This replaces "1.03 u above the archer's feet and 1.125 u ahead of the archer" in 17.3. Posts, watch platforms, aim, range, targets, damage and timing are unchanged.

### 17.5 Living characters, falling arrows, sound and an in-run menu (2026-12-22, quick 261222-q4v)

Requested by the creator.

- **Facing.** A player's survivor faces the mouse pointer and moves with the keys. This replaces "Melee attacks strike in the facing direction" in section 4.2 only in how the facing is chosen: a strike still goes where the survivor faces. Walking away from the pointer is walking backward, at 2 u per second, without sprint. Sprinting turns the body into the run; an attack or a drawn bow turns it back to the pointer. Until the game has seen the pointer, the survivor faces its direction of travel. NPCs, zombies and animals face as before.
- **Drawing the bow.** Holding the button of the hand that holds the bow draws it, and releasing the button shoots; the shot can be cancelled (section 17.14). The arrow's speed grows evenly from 30% to 100% of 25 u per second over a full draw of 0.8 seconds, so the hold decides how far the arrow flies. A draw can start while the arm recovers from the last shot, not earlier than half its interval. Damage, stamina cost, wear and the 1.2-second interval do not depend on the draw. Opening a window, losing the bow or the arrows, or dying lets the string down without a shot.
- **Falling arrows.** Every arrow falls at 11.2 u per second squared and lives at most 4 seconds; it stops in the ground. This replaces "The arrow still flies in a straight line toward the aim point" in 17.2: the drawn bow points along the launch direction. Defending NPCs, archer zombies and camp archers shoot at full draw along the lower arc that meets their aim point. Arrow damage, reach of other attacks and the release height of 1.6 u are unchanged. The game shows the path of the player's own shot while the bow is drawn. An arrow that ends in the ground or in a structure stays visible for a short time; it still cannot be recovered.
- **Opening the own inventory.** The survivor swings the backpack to the front and opens it, or searches the pockets without one, and the window appears after about 0.55 seconds. Moving, attacking or being closed by the player ends it. The world continues. Stash, corpse, NPC and site windows still open immediately (acceptance scenario A-24).
- **Character motion.** Survivors and zombies have distinct motion for standing, walking, running, walking backward, turning, stopping from a run, jumping, landing, exhaustion, guard after a fight, different strikes of the right and the left hand, drawing and releasing the bow, searching the bag, eating, reaching, being hit and dying. This extends the list in section 13.3. With one attack button the two hands take turns; a single weapon is used by the hand that holds it, and two weapons still strike together.
- **Sound.** Every character action has a sound, positioned where it happens. Day, night and danger have ambient music. This replaces "No music in 0.1" in section 1, "music" in the exclusions of section 1.2 and "Music ... not required" in section 13.4. All character sounds and the music are generated by a tool in the repository and contain no recorded material. The limits on concurrent sounds in section 13.4 apply. There is a fourth volume for music; master, effects, ambience and music default to 80/80/60/50%.
- **In-run menu.** Escape in a run closes the open panel first and otherwise opens the in-run menu, which continues the game, opens the sound settings, or leaves the run. Escape no longer leaves the run by itself. The menu does not pause the world (section 3.2). The sound settings belong to the profile of the player. The start menu opens the same sound settings, because its music plays there too.

### 17.6 In-game screens in the Last camp style (2026-12-22, quick 261222-i0x)

Requested by the creator. It changes how the screens inside a run look and where their parts stand. It changes no gameplay rule.

- **Look.** The screens inside a run show rusted steel panels with rivets, headings on torn tape, a hazard-orange accent and a few dried blood marks. These screens are the inventory, the camp window, the construction site panel, the HUD and the spectator panel. This replaces "the interface keep their pixel art" in 17.1 for these screens. The start menu, the lobby, the in-run menu of 17.5 and the developer inspection hub keep their look.
- **Full-screen inventory.** The inventory and the camp window cover the whole screen with a dark backdrop, and the world stays faintly visible behind it. The inventory shows two panels side by side: the survivor with the equipment slots, and the carried storage. The stash or another nearby inventory adds a third panel. A storage cell is 44 px at 1280×720. A storage area that is higher than its panel scrolls. The game still does not pause. The construction site panel keeps its place on the right and does not cover the screen.
- **What stays visible.** While the inventory or the camp window is open, health, stamina and the carried weight stand in the top row and the day clock in the bottom row. The rest of the HUD is hidden: carried money, rest state, load effects, held items, arrows, food slots, the "Open inventory" button, the world help and the player list. The inventory shows the quick slots in its own bottom row. The night warning and the damage flash still appear.
- **Carried weight.** The weight counts toward the next limit: the soft threshold of section 4.1 while the load is Normal, the severe threshold while it is Heavy. The bar is filled by the same share. An overloaded survivor has a full red bar.
- **Item tiles.** A tile in a storage grid shows a short item name. A stackable item also shows its count; an item that wears out shows its durability as a number and a coloured bar. The background colour shows the kind of item: money, arrows, weapons, food, clothing, armor or bags. The tooltip has the full name and all details.
- **Text size.** At 1280×720 the item names, durability numbers, slot labels and quick slot numbers are 11 px and the counts on tiles are 14 px. All other text of these screens is 16 px or larger. In a larger window everything grows with it.
- **Survivor.** The survivor between the equipment slots is drawn in full colour and wears the current clothing, armor and bags. This replaces "Character silhouette" in the Inventory row of section 13.1.
- **Names of nearby inventories.** The stash is always "Camp stash". A survivor has the number of the People tab, for example "Survivor 7". Corpses and loot piles are numbered in the order the player first sees their names, for example "Corpse 1" and "Loot pile 2"; two players can have different numbers for the same pile. A name stays the same while the list changes, two inventories never share one, and no name shows an internal id.
- **Unchanged.** Item rules, transfers, controls, all other wording, keyboard focus order, saves and network data. The stash filter of section 13.1 is still later work.
- **Open, dropped on 2026-12-28.** At an interface scale of 150% in a 1280×720 window the three panels do not fit. The game gets no interface scale setting, so this case cannot happen ([section 17.16](#1716-saves-run-settings-and-frozen-configuration-2026-12-29-phase-9)).

### 17.7 Zombie campaign rules (2026-12-22, phase 8)

Requested by the creator. The creator made these decisions while the campaign was specified (D-01 to D-07 on 2026-11-18, D-08 to D-12 on 2026-11-21); the [campaign specification](../../.planning/phases/08-zombie-campaign-and-outcomes/08-SPEC.md) has them in full. This amendment brings the older text above to them. The tables in sections 3.2, 7.4, 9.5, 12.2, 13.1, 13.2 and 14.3 have the current values.

- **Wave sources (D-01).** A regular or retaliation wave comes from the surviving portal nearest to the main building on each side, so one event has zero, one or two sources. A regular wave uses the portals alive at that nightfall. Retaliation uses the portals alive after all destruction of that moment. This replaces "One per surviving portal per eligible night" in section 3.2, "Each surviving portal receives one regular wave on an eligible night" in section 9.4, "one additional retaliation wave from every surviving portal" in section 9.5, "one wave per surviving portal" in A-02 and "every surviving portal schedules extra retaliation" in A-34.
- **No limit on living zombies (D-02).** A ready wave is released at its normal pace, however many zombies are alive. This replaces "The proposed active-zombie cap is 300 across regular attackers, defenders, and retaliation together", "This is an active living-enemy limit, not a corpse cleanup limit", "if the cap is full, wait to release further queued enemies" and the word "limits" in "These limits and priorities are configurable" in section 9.6, the column "Maximum active defenders from this portal" (40 / 60 / 80) in section 9.5, "caps" in the zombie progression row of section 12.2 and in the escalation line of section 16, and "fill active-enemy cap" in A-35. "Population limits" in section 12.3 now means the limits of recruited survivors and wildlife. Living zombies and their possessions are still never deleted to make room.
- **Silent defenders (D-03).** Real damage to a living portal brings defenders from that portal, even when another portal is nearer to the camp. They come after a silent two-second delay, without a cue, a sound or a message. The normal feedback of the hit stays. This replaces "a two-second warning" in section 9.5, "defense/retaliation warning" in section 13.3, "warnings" in the portals row of section 12.2 and "warning" in "warning/release durations" in section 16.
- **Releases and ready times (D-04, D-08).** Each portal destruction makes its own retaliation ready at once when that moment is resolved, without a warning, a countdown, a sound or a delay. A portal finishes its current release before it starts another. It then takes a ready wave by priority: defense, retaliation, regular. A wave that is not ready yet does not hold up a ready one. A wave keeps the stage and the generation inputs of the moment that triggered it, also when it is released after a later dawn. Dawn cancels the regular zombies that have not spawned. A destroyed portal cancels its own waiting zombies; they do not move to another portal. This replaces "Destroying a portal triggers a warning to all players" and "ten-second warning, then" in section 9.5, "after warning" in A-34, "retaliation" in the list of visible feedback in section 13.1 and in the list of required sounds in section 13.4, and "the start of retaliation" in the last paragraph of section 13.4. In sections 9.6 and 11.1 and in A-41, the saved "warnings" are now the ready times of the waves.
- **Squad (D-05).** A squad takes ready armed warriors first, in the mix of 4 melee and 4 archers. Other available warriors who can fight fill the free places, including injured warriors and warriors with only their fists. The members are fixed at launch: a member who dies or comes under player control leaves the squad and is not replaced. This replaces "8 combat-ready warriors" and "fill shortages with other ready warriors" in section 7.4.
- **One squad per side until it is back (D-06).** Recall, success or a lost target starts a normal walk back to the squad's own side. The side takes no new order until the remaining members are back and can rejoin the allocation; until then they count as being in an assault. An order without members ends at once. In section 7.4, "One per side" and "an existing assault on that side" now include the returning squad.
- **Dawn and dusk (D-07).** A retreating zombie that has not left at nightfall attacks again from where it stands, and it can retreat at the next dawn. A zombie that reaches a living portal in the same moment as nightfall leaves first. When an exit and the destruction of the final portal fall together, the destruction wins and the zombie stays with its belongings. This adds to section 9.4 and replaces no sentence there.
- **Portal destruction without a message (D-09).** The world shows the destruction effect and the permanent ruins, and the map marker of a known portal changes. There is no separate message, neither to nearby players nor to the camp, and an unknown site stays hidden.
- **Map, key and clock (D-10).** The minimap shows the whole map in a fixed frame. M opens and closes the expanded map with the same discoveries, and Escape also closes it. The expanded map takes the gameplay input while the world goes on. The HUD shows the day, daylight or night, and the stage. In the background the sun moves from left to right from dawn to dusk and the moon from dusk to dawn. This motion shows the progress, so the clock has no countdown and no progress bar. This replaces "Tab" in section 13.2 and "day/time" in section 13.1, and it removes the countdown that the HUD clock got on 2026-11-30.
- **Rally prompt (D-11).** Each rally point shows one nearby action for its side, with the stationed and ready counts, the planned mix, the next known portal and the price in carried money. One press sends the squad. While the order is active, one press recalls it for free. While members walk back, a disabled "Returning" shows how many are still on the way. When Send is not possible, the prompt shows the reason: too few ready warriors, an assault on this side, a squad on its way back, no surviving portal, too little carried money, or out of reach. This replaces "A shortage of ready warriors, an existing assault on that side, or no remaining portal makes the action unavailable without charging" in section 7.4; an unavailable action still charges nothing.
- **Victory card and defeat screen (D-12).** The victory card lies over the live world and over any open panel, and that panel keeps its input. The card takes only its own clicks. In a solo run Continue closes the card. In a LAN run only the host's Continue closes it, for everyone. The defeat screen shows the day, every cause that applies and an earlier victory. This replaces "A victory overlay offers Continue and Main menu while the world continues running" in section 2.3 and adds to "Defeat ends active play and offers loading an earlier save, starting a new run, or returning to the menu" there. Loading an earlier save arrives with the save system.
- **Configuration.** The configuration files hold these rules. Their checks refuse the removed limits, the removed warning values and the old "every surviving portal" values, so that an old rule cannot come back unnoticed. The warning samples of the inspection hub stay as historical assets; the game does not use them.
- **Unchanged.** The stage table of section 9.3; portal health 2,500 / 5,000 / 8,000, defensive wave sizes 6 / 10 / 14 and minimum defensive stages 0 / 1 / 2; the release times of 90, 10 and 60 seconds and the 30-second cooldown; the assault price, the squad size and the free recall; the 300 active zombies of the scale and stress target in sections 1 and 14.2; the dawn rules of section 9.4; the 24 u of exploration and the rule that unexplored ground hides portals and enemies.

### 17.9 Camp buildings, jobs and places (2026-12-23, quick 261223-m4l)

Requested by the creator. It adds three camp buildings (barracks, sawmill, workshop), three jobs (worker, lumberjack, workshop master), wood and four more items, night shelter, an alarm bell and foraging. The places of the camp become the only limit on people. The number 17.7 belongs to the zombie campaign amendment of phase 8. The number 17.8 is not used. The tables in sections 2.1, 3.2, 4.3, 5.3, 6.2, 6.4 and 7.1 have the current values. In this section a level of a building is what the older sections call a tier, and the ids IT-01 to IT-29 are the rows of the item table of section 5.3 in their order.

- **Places.** The places limit the people of the camp: nobody can be recruited beyond them. The main building gives 6 / 8 / 10 places at levels 1 / 2 / 3. A barracks gives 10 / 20 / 30 places at levels 1 / 2 / 3. Only a completed, standing level counts. Every survivor counts, of every job, guards too. Each survivor that a player controls takes one place. Recruiting is refused without a charge when the people have reached the places. The total cap of 100 in section 6.4 stays as an upper bound. Nobody is removed when players join or when a building with places is destroyed: recruiting is blocked until a place is free. The separate limit for survivors without a job is gone. The fire stays the place where idle survivors wait. In the table of section 6.4 the row "Unassigned capacity at main tier 1 / 2 / 3" (8 / 12 / 16) gave way to the row "Places at main tier 1 / 2 / 3". This replaces "The fireside limit counts **unassigned NPC survivors**, not the entire camp." in section 6.4: the limit counts the whole camp. This replaces "An unassigned builder or hauler still counts while away working." in section 6.4: every survivor counts, wherever it is. This replaces "Assigning a role frees a place even if the assigned NPC is waiting for equipment." in section 6.4: giving a job frees no place. This replaces "Player-controlled survivors do not occupy NPC fireside places." in section 6.4: a survivor that a player controls takes one place. This replaces "Only a completed main-building upgrade increases fireside capacity." in section 6.4: a completed main building level or a completed barracks level adds places. This replaces "voluntarily changing an NPC to unassigned is blocked if it would exceed fireside capacity." in the supporting rules of section 6.4: no limit refuses that change. This replaces "An involuntary return to NPC control may temporarily exceed the unassigned limit; the survivor and belongings remain, and additional purchases/unassignments stay blocked until space exists." in the supporting rules of section 6.4: the survivor and the belongings remain, and only purchases stay blocked while the people have reached the places. This replaces "Each main upgrade also raises fireside capacity." in section 8.1: each completed main building level raises the places.
- **Start.** A new run has 6 survivors on 6 places: one for each starting player, the rest for the computer. The camp is full at the start. While these six live, nobody can be recruited until the main building is level 2 or a barracks stands. The count word in the confirmed defaults of section 2.1 was eight and is six. The stash also holds 10 hammers, 10 axes, 5 wood, 5 potatoes and 5 metal scraps. The table in section 2.1 has the current rows.
- **Scope.** This replaces "Crafting, raw material harvesting" in the exclusions of section 1.2, only for the five workshop products, the wood of the sawmill and foraging. Cooking, the making of rags, equipment shops and the repair of equipment stay excluded. Clearing trees still gives no wood: the sentences about that in sections 3.1 and 8.2 stay true. Wood comes from the sawmill and from foraging. This replaces "The only continuing sources of ordinary equipment are zombie loot and purchased recruits' basic outfit." in section 9.2: the workshop and foraging are two more sources. This replaces "None of these exceptions introduces an equipment shop or crafting." in section 9.2: there is still no equipment shop, and the only crafting is the five workshop products.
- **Items.** There are five new item definitions, 25 to 29: IT-25 Hammer, IT-26 Axe, IT-27 Wood, IT-28 Potatoes and IT-29 Metal scraps. The table in section 5.3 has their rows. Hammer and axe are tools and real weapons. Each has its own row in the attack table of section 4.3: the hammer deals 14 damage, the axe 22. Their durability falls by one for each successful hit in a fight, by the rule of section 4.3. Building, repair, clearing and sawing do not lower it. A tool at durability 0 cannot be used, like any broken weapon. The axe also arms a melee warrior; the hammer does not. This replaces "Melee preference: metal bat, machete, wooden club, knife." in section 7.2: the order is metal bat, machete, axe, wooden club, knife. Wood and metal scraps are materials. Their tiles have the background colour of clothing (section 17.6). Potatoes are a food with a row in the table of section 6.2, and they can be sold like other food.
- **Buildings.** A player orders each building at its fixed site and pays with carried money. Workers build it, as for walls and towers. The rules of sections 8.2 and 8.3 apply: one order per site, the unfinished frame, the upgrade, damage, the repair fee and the rebuild. The barracks stands left of the main building. The workshop stands right of it. The sawmill stands further right, inside the first wall and before the tower. The barracks and the sawmill have three levels; the workshop has one. A level needs the same completed main building level. The buildings block nobody and do not move the camp border. The tables below have the sites and the values of every level.
- **Jobs.** There are three new jobs: Worker, Lumberjack and Workshop master. The table in section 7.1 has their prices and tools. Only survivors with the Worker job build, repair and clear. A worker takes a hammer from the stash. A worker without a usable hammer does no paid work, also in the middle of a task: it goes home and gets a hammer, and the order keeps its progress. Workers at one site stand beside each other. At a building the first one stands at the edge of the reach and the next ones a little nearer. At a clearing everybody stands at a tree, from whichever side they come, so that the axe meets the wood. A worker counts from the edge of the reach on, so its place changes no work. A worker that clears trees needs only its hammer; the axe in its hand is part of the picture. An idle worker hauls and waits at the fire. A lumberjack needs an axe. The sawmill level limits the lumberjacks: 2 / 4 / 6. There is one workshop master while a workshop stands. A survivor that a player controls counts in the limit of its job. Without the building, or when the job is full, the job cannot be given. A lumberjack whose sawmill is lost keeps the job and hauls. A survivor without a job hauls and waits at the fire. Making a survivor unemployed costs 0, and no limit refuses it: in the table of section 7.1 the Unassigned row had the price 5 and the building work, and now has the price 0 and idle hauling. A recruit arrives unemployed. A missing tool makes the survivor wait, as before. This replaces "Unassigned work priority is: paid main-building repair, paid outer-wall repair, other paid repair, paid construction/upgrade, paid tree clearing, corpse hauling, fireside idle." in section 7.3: the whole order is now the work order of the worker, and a survivor without a job keeps its last two steps, corpse hauling and waiting at the fire. This replaces "Up to three unassigned workers may contribute to one construction/repair/clearing task." in section 7.3: up to three workers may. This replaces "then unassigned workers repair to full health" in section 8.3: then workers repair to full health. This replaces "eligible unassigned workers continue when safe" in section 8.3: eligible workers continue when safe.
- **Making room.** A survivor that has no room for the goods of its job or for food makes room at the stash. It first brings away loot, materials, spare clothes and broken things, then spare weapons, tools, arrows and armor, then food above its reserve. When that is not enough and the stash has clothes or a bag with more room, it takes them; an unemployed survivor does not do this. When the goods need a free hand, the thing in the hand goes into the pack, and only when it does not fit there, to the stash. The tool of the job never leaves the hand for this. A survivor that already carries goods and must make room for food brings the goods and its spare things to the stash on one walk. What it holds in its hands stays there, because that gives no room in the pack. So it can fight with its weapon on that walk too. Apart from a change to clothes or a bag with more room, a survivor never gives away what it wears, the tool of its job, its best weapon with its arrows, better armor or its food reserve. A bow as goods is the one exception: beside a bow a hand holds only arrows (section 4.2), so a survivor that carries a new bow to the stash first puts away what both hands hold, into the pack and else to the stash, also when that is its best weapon. Spare clothes and bags go to the stash together with their content when nothing in them is needed. Nobody walks to the stash for this at night or during an alarm, and nobody walks there for food that does not fit into the pack. A survivor that is on this walk at nightfall, when the bell rings, when a hostile comes near or when its job changes, ends the walk. What it wanted to bring away is its own and no goods: the survivor keeps it, fights with its weapons from it, and makes room again later when that is still needed. Only unemployed survivors and workers make room for loot. Guards leave their post to make room for food, but not for loot. When nothing helps, a lumberjack or a workshop master waits, and the panel of the building says that there is no room. Every other survivor goes on with its work. A survivor that found no room tries again when its things or the stash change, else after 20 seconds.
- **Job change anywhere.** Any living recruit that no player controls can get or lose a job through the people menu of the main building, wherever the recruit is. The acting player must stand at the main building. A survivor that a player controls cannot be reassigned. A request to change a job names the job in which the player saw the survivor. When the survivor has another job by then, the request is refused, costs nothing, and the player reads that the job changed a moment ago. This replaces "Only living uncontrolled NPC recruits that have returned to the main-building/fireside area can be assigned through the local main-building people menu." in section 7.1. This replaces "A remote NPC cannot change role merely because the menu is open" in section 7.1. This replaces "role changes require the NPC back at the main building" in the camp-work amendment at the top of this document. At the moment of the change the running work of the old job ends at once. Its order, plant, animal, pile or store keeps its progress. A survivor that flees or comes home at nightfall first reaches safety; only a new guard job ends that at once. Then carried goods go to the stash first, then the gear of the old job that the new job does not need, then the new tool is taken, then the new work starts. The last table of this section says what happens in nine cases.
- **Night shelter.** At night every survivor who is not a guard and whom no player controls walks into the main building or a barracks and stays inside until dawn. Guards are the two warrior jobs. A player's place is only reserved: players do not go inside. A survivor outside the border comes home first, as before. All other work ends. No such survivor works at night, and the panel of a paid order that waits for the morning shows "Paused for the night." A survivor that carries goods, or owes the stash a tool or a weapon after a job change, brings them to the stash first. What the stash does not take it carries inside and brings after dawn. When the way to the stash is not safe, it goes to shelter with what it carries and brings it after dawn. It makes no trip for food or arrows then. The building is the nearest of the main building and the standing barracks that has a free place and that the survivor may walk to. A building stands when it is completed and not destroyed; during an upgrade the old level stands. A barracks never holds more people than it has places, and a survivor on its way to a barracks holds a place there too. When no building has a free place, the main building takes the rest, also above its own places. When no building can be reached, the survivor waits where it is and does not work. On the way it flees or defends as before, and it does not walk while a zombie is within 12 u of its way. This replaces "NPCs retreat toward safe interior positions and may perform safe interior tasks." in section 3.3. The sentence "Retreat does not teleport a character, delete cargo, or make it invulnerable." in section 3.3 stays true: the walk gives no protection.
- **Inside a building.** Inside means not drawn in the world and not attackable. Nothing hits a survivor inside, and it takes no damage. It attacks nobody, and no player can open its inventory. A sleeper ignores danger and hunger until dawn. A survivor inside still stands in the list of people. A sleeper comes out at dawn, at the bell, when it gets a guard job, when a player takes control of it, and when the building is destroyed. It is outside at once and unharmed, where it went in, and its place in the building is free at once. While a hostile is within 12 u of the place where a sleeper would come out, the sleeper stays inside after dawn too and needs no food, and it comes out as soon as no hostile is that near, or at once for one of the other reasons. A guard is never inside. A survivor that a player releases at a full barracks goes to another building.
- **Bell.** A player at the main building can ring the bell at any time of day. It costs no money. When the main building is destroyed, the run is lost (section 17.7): everything stops, an alarm that is on too, the bell cannot ring any more, and its line says so. Every player hears the bell, quieter when the player is far from the main building. Every player, also one without a survivor, reads one notice when the alarm starts and one when it ends. While the alarm is on, a small steady sign "Alarm is on" stands on every screen of the run; only the open large map covers it, as it covers the meters. A player who joins during an alarm sees only the sign. All survivors who are not guards and whom no player controls leave the buildings, the sawmill too, stop their work at once and defend the camp. The work keeps its progress. Goods that a survivor carries stay with it and go to the stash after the alarm. A survivor with such goods in a hand, for example a new bow that does not fit into the pack, keeps them there in every danger, also without an alarm, and takes no weapon into its hands. A thing of its own that a survivor brings away only to make room is no such goods. The survivor fights only with a melee weapon that its other hand already holds. Without one it stays out of the fight: it gets away from a near hostile and brings the goods to the stash first, and then it answers the bell. With no way out it stops and waits with the goods. All this holds for every job, also for a survivor that has just got a guard job: when the goods are in the stash, it takes its weapon and guards. A guard that is within reach of the stash when a hostile is near, or gets there on its flight, does not run on: it puts the goods down at once and fights. A recruit that is bought during an alarm answers the bell too. A guard that got its job before the bell stays a guard and does not answer it. Each of the others stands at the guard post nearest to the nearest hostile, at a wall or at the main building. With no hostile anywhere it stands at the guard post nearest to itself. A hostile on ground that nobody has explored does not count for this, so the bell does not show where hidden zombies are. On a side without a wall the guard post is 9 u from the middle of the camp, as in section 17.7. It fights a hostile at or within 12 u of it by the rules of a guard. While the alarm is active this takes the place of the flee-first rule of section 3.3 for them. Such a survivor eats food that it carries when it is hungry and no hostile is that near. It makes no trip for food or arrows, and nightfall does not send it inside. A ring during an alarm changes nothing and is no refusal.
- **Weapons at the bell.** A survivor first takes the strongest weapon that it carries, in its hands or in its pack, into its hand. It takes a weapon from the stash only when the damage of that weapon is higher: first a free wooden club, else a bow with up to 20 arrows. Equal damage is not higher. A bow counts only with an arrow. A survivor with a bow of its own and no arrow first takes up to 20 arrows for it. So a lumberjack keeps the axe: its damage is 22, the club has 18 and the bow 22. A worker takes a club, 18 against the 14 of the hammer, or else the bow. An unarmed survivor takes a club, or else the bow. Nobody takes more than one weapon, or a second weapon of a kind that it carries. After a survivor has tried at the stash it does not go there again. It does not walk to the stash while a hostile is within 12 u of the way; then it goes to its post with what it has. With nothing better in the stash each fights with the tool or with the fists. The tool stays with the survivor, in its hand or in its pack, and comes back into the hand after the alarm. A survivor that cannot keep its tool takes no weapon. An unemployed survivor takes no food and no other gear from the stash at the bell.
- **End of the alarm.** The alarm ends by itself when for 20 seconds without a break no hostile has been within 30 u of the camp border or inside the camp. With no hostile that near at the ring, it lasts 20 seconds. Then everyone returns to shelter or to work. Only a survivor that took a weapon or arrows from the stash goes there first. It puts back everything it carries that is gear of another job and not of its own. So a hunter keeps the bow and the arrows, and a survivor whose new job needs the weapon keeps it. A return that the stash cannot take never stops work: the survivor keeps the weapon, goes on with its work and brings the weapon back as soon as the stash can take it, a sleeper after dawn. Until then it takes no second weapon. A survivor that dies drops the borrowed weapon with its body, like everything it carries. A borrower that a player takes over keeps the weapon. When the player leaves it, it answers the bell again, or it brings the weapon back. A ring after the end starts a new alarm.
- **Sawmill.** By day, before the evening, a lumberjack with an axe that carries no goods goes inside when there is a place and the store is not full: at dawn, and again after an alarm or when it gets an axe. The level also limits the lumberjacks inside: 2 / 4 / 6. Inside they are like sleepers: not drawn in the world and not attackable. Each lumberjack inside makes one wood in 60 seconds of daylight. So a full crew works the whole day and has the store about nine tenths full in the evening. Wood is counted exactly by the time that lumberjacks spend inside; nothing is random. The wood goes into the sawmill's own store, which holds only wood: 20 / 40 / 60 by level. A full store stops the work until the evening, and the part of a wood that was begun is lost. The lumberjacks inside wait there. A lumberjack outside that finds no place or a full store hauls. A lumberjack whose axe is gone leaves the sawmill at once and gets another one before it saws again. Without an axe no wood is made. In the evening, the last 45 seconds of daylight (table in section 3.2), every lumberjack with an axe carries wood to the stash, also one that had no place inside. It carries at most 5 per trip, and only what fits into its pack. Nobody carries wood before the evening. While a hostile is within 12 u of the place where a lumberjack would come out, the lumberjack stays inside the sawmill in the evening and at night too. It comes out as soon as no hostile is that near, at once at the bell, and then carries wood or goes to shelter. Wood that is left over stays in the store, with the part of a wood that was begun. While the way to the stash is not safe, the wood stays in the sawmill too. A lumberjack that still carries goods brings them to the stash first and does not saw until they are there. A destroyed sawmill loses its store, and its lumberjacks stand outside unharmed. An upgrade keeps the store. A sawmill works while it is day, at least one lumberjack is inside and the store is not full. A working sawmill shows a moving saw and plays a saw sound.
- **Workshop.** A player at the workshop opens its panel. The panel lists five products: axe, hammer, bow, arrows and wooden club. One click adds one product to the queue. It costs no money and needs no master. The queue holds at most 8. A click on a product in the queue takes it out again and costs nothing. Wood is used only at the moment a product is finished, so a product that is taken back loses only the time worked on it. By day the master stays at the workshop while it stands: it fetches wood, works or waits there, and hauls no loot. This limits "An idle specialist may haul" in section 7.3. The master carries wood from the stash to the workshop, 5 per trip, into a wood store of 10, and makes the queued products one after another. It fetches wood only when the next product lacks it. The panel shows the wood in the workshop and in the stash, and how much of the first product is done, in percent. While no work is done, the panel names the true reason: the night, the alarm, danger, no safe way, no room, a full store, no wood, or a master that is on the way or busy. Nothing is made at night. Finished products wait in the workshop's own store. It holds at most 8 finished recipes; the ten arrows of one recipe count as one. The master carries them to the stash in the evening, and by day as soon as the store is full; then it works on. A single tool or weapon that does not fit into the pack travels in a free hand. While the way to the stash is not safe, the products stay in the workshop, and the master works on with the wood that is there. A made tool or weapon has full durability. A destroyed workshop loses its wood, its queue, the time worked and its finished products. What the master carries at that moment still goes to the stash. An axe costs 3 wood and 60 seconds. The recipes table below has all five. No recipe may cost more wood than the wood store of the workshop holds; the game refuses such a configuration when it loads.
- **Foraging.** By day a gatherer with no berries or fruit to pick goes outside the camp border, 4 to 14 u, when the way and the spot are safe by the rules of section 3.3. It tries the nearer border first, then the other one at the same distance. When a portal or the end of the map lies before the spot, it searches at the least distance. A trip starts only when the gatherer carries no goods, has room for at least one kind of find, and has enough daylight for the walk, the search and the way back with the heaviest find. There the gatherer digs and searches the ground for 20 seconds and brings what was found to the stash: nothing, or a small amount of potatoes, arrows, metal scraps or wood. One draw by the weights of the finds table below decides it; nothing has the weight 7. While the camp border is not farther out than the first wall, one gatherer that searches a whole day brings about 3 wood, 6 potatoes, 4 arrows and 3 metal scraps; behind a farther wall the ways are longer and it brings less. What does not fit into the pack is lost. After a search without a find the gatherer searches again from where it stands. Danger, nightfall, the bell, a meal, a job change or a player who takes control ends a search: the time searched is lost, and goods already found are kept. A gatherer hauls loot only when it can neither pick nor search. By day a gatherer that is outside with nothing to do walks home. The finds of a run are fixed by its seed: a loaded run finds what it would have found without the save. This adds to the Gatherer row of section 7.1 and replaces no sentence.
- **People tab.** The people menu of the main building is a job list. The header shows the people and the places, the number of the unemployed, the carried money and the recruit button with its price. The first row is the unemployed, then comes one row for each job, and the last row is the survivors that players control. Each job row shows its count, or its count and limit, with a minus and a plus. Under that it shows the price of the job and the tool it needs, or the reason why nobody can get the job now; the details of the row always show the price. One press of plus gives the job to one unemployed survivor for that price. One press of minus makes one survivor of the job unemployed, for free. When the stash has no such tool left, plus still works, and the row says that the survivor will wait for one. The game picks who moves: the selected person first, then one that waits for a tool, then an idle one, then by the order of the list, and last one who is out with a squad. It never picks a survivor that a player controls. After an accepted press no plus or minus works until the player's world shows the change, for at most ten seconds. The people of the selected row are listed beside it, each with its present activity. A person stays selected only while the list beside shows it. The tab works with 40 people and with more jobs than fit one screen, by keyboard too. This replaces "fireside/total population limits, role counts, individual role assignment" in the people menu row of section 13.1: people and places, one row for each job with its count, and a minus and a plus for each job.
- **Panels, pictures and sounds.** The main building, the barracks and the sawmill show how many people are inside: in the world by a label over the building while somebody is inside, and in their panel. The panel of a barracks, a sawmill or a workshop opens before the building is built too. It says what the building is for, what happens there now, its numbers and what the next level gives. At every site a paid order that waits gives its reason: the alarm, the night, danger, no safe way, nobody with the Worker job, workers that wait for a hammer, or workers that are busy. The three new buildings have pictures for each level, for building, damage and ruin, in the pixel style of the walls and towers. They stand in front of the plants and behind people, animals, bodies and arrows. There are new generated sounds for the bell, the saw, the workshop and the digging of a gatherer. The saw has five sounds and never plays the same one twice in a row. Saw, workshop and digging stay in the background: other sounds go before them, at most two of one kind play at once, and they are quieter while the player is in danger. A gatherer that searches the ground has a digging movement of its own. This adds to the lists of sections 13.1, 13.3 and 13.4 and replaces no sentence there.
- **Item tooltip.** This extends "The tooltip has the full name and all details." in 17.6. The tooltip, and the same details for the keyboard focus, show one line with the damage of an item that has a row in the attack table of section 4.3. They show one line with the armor in percent for an item that has a row in the armor table of section 4.3. An item without such a row shows no such line. The bow shows its damage; arrows show none. A broken item keeps its line, and "Broken" stands below it. The products in the panel of the workshop show the same lines.
- **Zombies.** The rule: zombies attack a barracks, a sawmill or a workshop like a tower. They do not go inside. People inside are safe while the building stands. The code that sends zombies to these buildings is not delivered with this amendment. It is roadmap backlog item 999.19. Until that item is done, zombies walk past the three buildings and strike none of them. An arrow or the spit of a zombie that is meant for something behind such a building, often the main building, hits the building in its way and damages it. Delivered now: health, damage, repair, rebuild, and the rule that a destroyed building puts everyone inside it outside.
- **Saved games.** A saved game made before this amendment is not loaded, and nothing converts it. The game refuses it like any save of an unknown version, and the file stays as it is (section 11.2). A new save holds the buildings, the people inside, the stores, the queue with the time worked, the finished products with their number of items, the alarm, the survivors that took a weapon for it, and the foraging trips. This adds to the list in section 11.1.
- **Changed numbers.** A saved game loads also after the numbers of this amendment were changed. This adds to section 11.2. A sawmill or a workshop with more goods than its store now holds keeps them; its work or its fetching waits until there is room. A queue above a lowered limit keeps all its products and takes no new click until it is below the limit. Work already done on a product counts against the new time of the recipe. The wood is taken at the finish by the current recipe, and finished products keep the number of items they were made with. When a building holds more people than it now has places for, the extra ones step outside unharmed and look for another place. A queued or finished product whose recipe is no longer in the configuration is missing required content.
- **Configuration.** Every number and every timing of the rules of this amendment is in a configuration file. The buildings, the bell and foraging have their own file; the tables below have its values. This adds one domain to the list of section 12.2. This replaces "tiered fireside limits" in section 12.2: tiered places. This replaces "All 24 baseline definitions" in section 12.2: all 29 baseline definitions. This replaces "strictly increasing default fireside capacities" in section 12.3: strictly increasing default places of the main building. This replaces "four assigned NPC roles" and "24 baseline item definitions" in release gate 2 of section 14.1: seven assigned roles, 29 definitions, and the three new buildings with their levels. This replaces "two players buying the last fireside place" in section 10.2: two players buying the last free place. This replaces "Fireside counting during temporary control transitions" in section 16: the counting of people and places during temporary control transitions. For "A remembered unassigned role follows the temporary fireside-overflow rule." in section 10.3 the meaning is now: the survivor stays in the camp without a job, also while the camp has more people than places.
- **Acceptance scenarios.** The rows of section 14.3 stay in place with their numbers. Their new results are these. A-01: six survivors in total, not eight. A-10: a new camp is full, so buying is blocked without a charge; giving a job frees no place; a completed main building level or barracks level adds places; a level that is only paid adds none. A-12: all seven jobs; only workers do paid construction, repair and clearing; a survivor who is away gets the job, ends the work and comes to the stash. A-16: survivors who are not guards and whom no player controls go inside; none of them works at night; the rest of the result stays. A-17: workers do the work; clearing still gives no wood. A-18: the places 6 / 8 / 10 instead of fireside limits. A-28: the last free place instead of a fireside place.
- **Unchanged.** The total cap of 100, the prices of the four older jobs with a price (gatherer, hunter, melee warrior and warrior archer), walls, towers and the main building numbers of section 8.1, the rules of sections 8.2 and 8.3, gathering and hunting of section 6.3, the sale of food, the stash rules, flee-first by day without an alarm, zombie loot with its food roll among berries, fruit and meat, and every rule this section does not name.
- **Open.** With one barracks site the camp has at most 40 places: 10 from the main building and 30 from the barracks. The Scale row of section 1 names 60 to 100 survivors, and section 14.2 tests about 100. This amendment does not change those targets. A later decision of the creator settles how they fit the 40 places.

Sites. Each building has one fixed site. The x value is the place of the site in u from the main building; a negative x is left of it.

| Site | Kind | Side | x in u | Interaction radius in u |
| --- | --- | --- | ---: | ---: |
| `left.barracks.1` | barracks | left | -6.7 | 3 |
| `right.workshop.1` | workshop | right | 6.6 | 3 |
| `right.sawmill.1` | sawmill | right | 13.1 | 3 |

Levels. The price of a level is paid to build level 1, or to upgrade from the level before. Work is counted in worker-seconds. Workers are the survivors that can hold the job of the building. The wood store counts wood, and the product store counts finished recipes. A dash marks a value that the kind of building does not have.

| Level | Kind | Level number | Places | Workers | Wood store | Product store | Maximum health | Price | Work | Rebuild price / work | Full valuation | Repair fee | Completed main level needed | Previous level |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | ---: | ---: | ---: | --- |
| `barracks-1` | barracks | 1 | 10 | — | — | — | 300 | 60 | 40 | 60 / 40 | 60 | 30 | 1 | none |
| `barracks-2` | barracks | 2 | 20 | — | — | — | 450 | 120 | 60 | 120 / 60 | 120 | 60 | 2 | `barracks-1` |
| `barracks-3` | barracks | 3 | 30 | — | — | — | 600 | 200 | 80 | 200 / 80 | 200 | 100 | 3 | `barracks-2` |
| `sawmill-1` | sawmill | 1 | — | 2 | 20 | — | 250 | 50 | 40 | 50 / 40 | 50 | 25 | 1 | none |
| `sawmill-2` | sawmill | 2 | — | 4 | 40 | — | 375 | 100 | 60 | 100 / 60 | 100 | 50 | 2 | `sawmill-1` |
| `sawmill-3` | sawmill | 3 | — | 6 | 60 | — | 500 | 160 | 80 | 160 / 80 | 160 | 80 | 3 | `sawmill-2` |
| `workshop-1` | workshop | 1 | — | 1 | 10 | 8 | 300 | 80 | 50 | 80 / 50 | 80 | 40 | 1 | none |

Recipes of the workshop. Each row is one click in the panel. The master needs the wood and the seconds of work by day to make the quantity.

| Product | Quantity | Wood | Seconds |
| --- | ---: | ---: | ---: |
| IT-26 Axe | 1 | 3 | 60 |
| IT-25 Hammer | 1 | 2 | 40 |
| IT-07 Bow | 1 | 3 | 60 |
| IT-02 Arrows | 10 | 1 | 30 |
| IT-04 Wooden club | 1 | 2 | 40 |

Finds of a foraging search. One draw picks a row by its weight, or nothing with the weight of the settings table. The amount is drawn from least to most.

| Item | Least | Most | Weight |
| --- | ---: | ---: | ---: |
| IT-28 Potatoes | 1 | 2 | 4 |
| IT-02 Arrows | 1 | 3 | 2 |
| IT-29 Metal scraps | 1 | 1 | 3 |
| IT-27 Wood | 1 | 1 | 3 |

Settings. Each row is one value of the configuration file of the buildings.

| Key | Value | Meaning |
| --- | --- | --- |
| `sawmill.secondsPerWood` | 60 seconds | Daylight time in which one lumberjack inside makes one wood |
| `sawmill.carryPerTrip` | 5 wood | Wood that a lumberjack carries to the stash in one trip |
| `workshop.queueLimit` | 8 products | Most products that the queue holds |
| `workshop.woodPerTrip` | 5 wood | Wood that the master carries to the workshop in one trip |
| `alarm.calmSeconds` | 20 seconds | Time with no hostile near the camp after which the alarm ends |
| `alarm.threatRangeUnits` | 30 u | A hostile within this distance of the camp border keeps the alarm active |
| `alarm.borrowMelee` | IT-04 Wooden club | The melee weapon that a survivor may borrow; it is tried first |
| `alarm.borrowBow` | IT-07 Bow | The bow that a survivor may borrow when no club is taken |
| `alarm.borrowedArrows` | 20 arrows | Arrows that are taken with a borrowed bow |
| `foraging.searchSeconds` | 20 seconds | Time of one search of the ground |
| `foraging.minimumUnits` | 4 u | Least distance of the search spot outside the camp border |
| `foraging.maximumUnits` | 14 u | Greatest distance of the search spot outside the camp border |
| `foraging.nothingWeight` | 7 | Weight of finding nothing in the draw of a search |
| `presentation.sawCycleMilliseconds` | 800 milliseconds | Time of one full saw movement; the saw picture runs once and one saw sound starts in each cycle |
| `presentation.workshopSoundMilliseconds` | 1600 milliseconds | Time between two workshop sounds while the workshop works |

Job change. What happens to a survivor whose job is changed, by what the survivor does at that moment.

| At the moment of the change the survivor is | What happens |
| --- | --- |
| inside the sawmill, sawing | It leaves the sawmill at once and brings the axe to the stash |
| on its way to a building at night | It ends the walk, brings what it owes to the stash, and then goes to the building |
| asleep inside at night, and the new job is no guard job | It sleeps on. At dawn it brings the old gear to the stash and starts the new job |
| asleep inside at night, and the new job is a guard job | It is outside at once and takes up the guard duty by the existing rules |
| crafting in the workshop | It stops. Wood in its hands goes back to the stash. The wood in the workshop, the queue and the products stay there for the next master |
| carrying wood or products in the evening, or food, finds or loot | It delivers them to the stash first |
| foraging, gathering, hunting or hauling outside the camp | The trip ends, the reservation is released, and it comes home with what it carries |
| a guard on a post | It leaves the post and returns the guard weapons to the stash. During an alarm, with a new job that is no guard job, it answers the bell with these weapons first and returns them after the alarm |
| answering the bell, on the way to the stash or defending | The alarm goes on for it, also when the new job is a guard job: it defends until the alarm ends. Then one stash trip returns the borrowed weapon and the old gear |

### 17.10 Clicks in the inventory and changeable controls (2026-12-25)

Requested by the creator. It changes how the player gives commands, and one item rule: where an item goes that the player takes with Ctrl + click. It changes no save and no network data.

- **Double click.** A double click with the left button on a container opens it, whether the survivor carries it or it lies in the other open inventory. A double click on carried food eats one unit. A single click does nothing, and neither does a double click on any other item. A press that becomes a drag is not a click. Until 2026-12-26 a single click did this; the creator changed it. The right-click menu keeps all its entries.
- **Ctrl + click.** This replaces "Quick transfer between open inventories" in section 13.2. With another inventory open, Ctrl + click takes an item out of it, or puts a carried item into the stash or into the open loot pile. An item that is taken goes into the carried storage; when it fits nowhere there, the survivor equips it in a free slot that fits, so a first backpack goes straight onto the back. Arrows are never put into a hand this way. Without an inventory that takes the item, it equips a carried item in a free slot that fits, the right hand before the left. When the item can go nowhere, the inventory says why. It never replaces an item that is already worn.
- **Controls page.** The in-run menu and the start menu have a controls page. Each action has two fields, and each field takes one key or one mouse button (left, right, middle, fourth or fifth). Quick transfer and splitting take neither the left nor the right button, and rotating does not take the left one, because plain clicks and drags use them. The actions are the ones of the table in section 13.2 that exist in the game; quick transfer and splitting are held together with a click or a drag. The map key joins the page together with the map.
- **Fixed inputs.** Escape, the keys inside menus, plain clicks, double clicks and drags, and the right-click menu cannot be changed. Combinations of keys cannot be assigned.
- **One button, one meaning.** A new button is taken away from every other action that listens in the same place, so a press never means two things. An action of the world and an action of the inventory can share a button, as Sprint and splitting share Shift. A mouse button given to a world action works only while no window is open.
- **Safety.** A field can be cleared. The page names every action without a button, and "Reset to defaults" restores all of them. The menu always opens with Escape, so the page can always be reached. This is how section 13.2's "Rebinding cannot make an essential action permanently inaccessible" is met.
- **Saving.** The controls are saved at once in the profile of the player, separate from saves and from the host. A missing or damaged file gives the defaults.
- **Hints.** The texts on the screen that name a key show the current one.

### 17.11 Cloth that moves: a cloak, flags and washing (2026-12-27, quick 261227-c1k)

Requested by the creator. It adds one item, one equipment slot and moving cloth in the camp. The method follows the MIT-licensed [Godot 2D Cloth and Verlet Physics Simulator](https://github.com/coffe789/Godot-2D-Cloth-and-Verlet-Physics-Simulator); the code is the game's own.

- **Cloak.** IT-30 Cloak is the thirtieth item definition. The tables in sections 2.1 and 5.3 have its rows. It has its own slot, "cloak", so a survivor wears it over a shirt or coat, armor and a backpack at the same time. It has no pocket, gives no protection and never wears out. Camp survivors do not put it on by themselves, as with caps and masks.
- **Cloth.** The hanging part of a worn cloak is a simulated cloth. It hangs from the shoulders, trails behind a runner, swings after a turn or a jump and waves in the wind. The cloak of a dead survivor falls with the body (section 17.12), settles on the ground and lies still for good at most three seconds after the body. Somebody who comes later sees it already lying there.
- **Flags.** Two flags fly on the roof of the main building. An arrow that hits a flag makes a hole in it, and a strong gust can tear a damaged flag further. New flags hang there each dawn.
- **Washing line.** A line with washing hangs in the camp. It waves in the wind and swings when somebody walks through it. This is the extra that the creator left open.
- **Only a picture.** Cloth is drawn by each computer for itself. It changes no rule, blocks nothing and hides no information that the player needs. It is not saved and not sent to the other players. The wind follows the clock of the world, so all players see the same wind; small folds and holes can differ.
- **Tears of a cloak.** A blow can tear a hole in the lower part of a worn cloak. The hole is only a picture too: the item stays whole, and the cloak is whole again when it is put on anew.

### 17.12 Falling bodies and dropped items (2026-12-27, quick 261227-r4g)

Requested by the creator. It changes how death and dropped items look, and how the own inventory opens beside loot. It changes no combat rule and no save. The network data get one new field.

- **Falling bodies.** Every character that dies falls as a body without strength: players, survivors with any job and zombies of every kind. The joints bend only as far as a body can. The blow or the arrow pushes it, its last movement carries it on, and someone who dies of weakness sinks down. Animals keep their own way of dying.
- **Held items.** What the dead character held in its hands falls out of them on its own and lies beside the body. It stays part of what the corpse holds (section 5.4) and disappears from the ground when somebody takes it from the corpse.
- **Dropped items.** An item that a survivor drops falls from the height of a hand and lies on the ground. Everybody sees the items that lie openly in a loot pile, up to 24 of one pile, but not their number, their durability or what is inside a bag. The meat of a dead animal has no picture of its own, because the animal lies there.
- **Coming to rest.** Bodies and items meet only the ground, never each other or a character. After a few seconds, at most about four after the first touch of the ground, they stop for good. Nothing moves them after that, with one exception: when somebody takes its backpack or puts one on it, the body falls once more from where it lies, without a push. Nothing rests above the ground. Somebody who comes later sees them already lying there.
- **Dropping.** The right-click menu keeps "Drop". While the player drags a whole carried item, the inventory also shows the field "Drop on the ground" in its bottom row. This is the confirmed world-drop target of section 13.2: a release anywhere else outside the grids still changes nothing.
- **Picking up.** A loot pile opens like a corpse, with Interact. When the own inventory opens while a corpse or a loot pile is in reach, it now also shows the third panel, so what lies on the ground can be taken there too. The panel then offers only corpses and loot piles. The stash and other survivors still open only with Interact.

### 17.13 Ground of several kinds and a lower ground line (2026-12-28, quick 261228-g7t)

Requested by the creator. It changes how the ground looks and sounds and where it lies on the screen. It changes no rule, no save and no network message.

- **Kinds of ground.** The map has seven kinds of ground in fixed stretches: the trodden earth of the camp, meadow grass, forest floor under the trees of the clearings, gravel, wet mud, burnt earth with ash around every portal and at both ends of the map, and the stone base a portal stands on. The two sides of the camp differ.
- **Pictures.** Each kind has its own picture of the surface the feet touch, of the small things that stand on it and of the earth below it. The pictures take the place of the one dark colour and of the white ground line. Where two kinds meet, the border is ragged. The light of the day falls on the ground as on the buildings.
- **Step sounds.** A walking, running or backward step of a survivor sounds like the kind of ground under the foot. A structure still comes first: boards at a wooden wall, tower or floor, plates at a metal one.
- **Lower ground line.** In a view of 1280 by 720 px the ground line lies at row 624 instead of row 540. Below it are only the action row and the strip of the map. The sky, the hills and the forests moved down with it.
- **Rally prompt.** The prompt at a rally point stood in the band below the old ground line. It now stands at the top of the playfield, below the hint, and grows downward with its text.
- **Made in the repository.** A generator draws the pictures, and the sound generator computes the steps. Nothing comes from a recording or from another game.

### 17.14 A button for each hand and clearer item facts (2026-12-29, quick 261229-h2s)

Requested by the creator. It gives each hand of a player its own button and its own interval, adds a way to cancel a bow shot, and shows more facts about items. It closes the view through the main building. The save format does not change. The network data change. The table in section 13.2 has the current buttons.

- **Two hand buttons.** The actions "Right hand" (left mouse button) and "Left hand" (right mouse button) take the place of the one attack action. Both are on the controls page of 17.10 and can be changed. A stored button of the old action "Attack" is read as the button of "Right hand".
- **What a hand does.** Each hand of a survivor that a player leads acts alone with what it holds. A usable melee weapon strikes. An empty hand punches with the values of the fists. A hand with the bow draws it while its button is held and shoots on release; the other hand must hold arrows, as before. A hand with a broken weapon, or with something that is no weapon, does nothing and pays nothing, and the HUD says why: "Weapon broken. Free that hand or change weapons." or "That hand holds no weapon." While such a notice shows, the HUD marks the tile of the hand that was refused. The arrows beside a bow are a part of the bow: while the bow is not drawn, their button does nothing and shows nothing. Arrows without a bow in the other hand give the notice.
- **Interval and stamina of a hand.** Each hand waits for the interval of its own attack and pays the stamina of that attack; one hand does not wait for the other. A held button strikes again as soon as the interval of its hand is over. A button that is pressed while its hand still recovers from its last strike is refused at first; when it stays held, the hand strikes as soon as it is ready. Any other refused strike ends the repeating until the button is pressed again. A weapon keeps its interval when it changes the hand: the new hand also waits until the interval of the weapon's last attack is over. The tile of each hand in the HUD shows the interval of that hand.
- **One blow of both hands.** When one hand begins a melee strike at most 50 ms after the other hand, everybody sees and hears one blow of both hands. The blow began with the first hand. This is for the picture and the sound only: each hand still waits only for its own interval.
- **Characters without a player.** Camp survivors without a player and zombies attack with the whole body, as before: both hands at once, the slower interval and the sum of the stamina.
- **Replaced text about the hands.** For a survivor that a player leads, this replaces "With two one-handed weapons, one input swings both together" and "A dual attack uses the slower weapon's interval and the sum of both stamina costs" in section 4.2, and "With one attack button the two hands take turns; a single weapon is used by the hand that holds it, and two weapons still strike together" in 17.5.
- **Cancel shot.** The action "Cancel shot" (Q) lets the string of a drawn bow down. The button of the hand that holds the arrows does the same while the bow is drawn. No arrow leaves the stack and nothing is paid. A bow button that is still held draws again only after a new press. This adds to the cases in 17.5 in which the string comes down without a shot.
- **A player who leaves.** When a player leaves or loses the connection, the survivor lets the string of a drawn bow down and closes its bag at once. This also holds when another player gets the survivor in the same moment.
- **Mark of a filled container.** The icon of a container that holds items has an orange plate with a dark edge in its lower left corner. The plate shows the number of items directly inside. Items inside a nested container do not count, a stack is one item, and above 99 the plate shows "99+". An empty container has no plate. The plate is on every icon of the inventory: in the grids, in the equipment slots and among the items of the stash, the ground, a corpse and another survivor.
- **Details of an item.** The detail card and the HUD tooltip of a held item have more lines. Under "Damage" a weapon shows "Stamina N per strike" and the bow "Stamina N per shot". Food shows "Health +N" and "Stamina +N". After "Storage W × H" a container shows "Holds nothing", "Holds 1 item" or "Holds N items". Wear shows as "Durability a / b".
- **Durability.** The word "Durability" takes the place of "Condition" wherever a player sees the wear of an item. The names inside the content files, the saves and the network data stay. One title stays as well, because the creator's approval of the sounds covers it: "Equipment condition reaches zero".
- **Inside of the main building.** From tier 2 on, the game draws a dark inside behind the door, the windows and the holes that damage leaves in the main building. It does so in every damage state and at every time of day, so the hills and trees behind the camp do not show through. The crates of tier 1, construction frames, rubble and the upgrade scaffold stay open. The other buildings have painted insides or are open timber, and they do not change.
- **Network.** The LAN protocol has version 9, and the search for games in the LAN asks with `KZ9?`. An attack request names the hand. The public state shows the hand that strikes. The private state of a player has the last attack and the interval of each hand and the number of items in a container. Computers with different protocol versions cannot play together.
- **Unchanged.** Damage, reach, intervals and stamina costs of the attacks, the draw and the flight of an arrow, the rules for what the two hands can hold together, armor, the save format and the list of items.

### 17.15 Living fights: force, wind-ups, heavy blows and a shove (2026-12-30, quick 261230-0l7)

Requested by the creator. It gives blows a force and bodies a weight, lets the blows of zombies wind up before they land, adds a heavy blow and a shove for players, and shows fights with new motion, blood, sparks and sounds. The save format does not change. The network data change. The tables in sections 4.3, 9.1 and 13.2 have the current values and controls.

- **Force and weight.** Every melee attack has a force (table in section 4.3), and every body has a weight: 2 for a survivor, and the weight of its kind for a zombie (table in section 9.1). An unarmed zombie strikes with the unarmed force of its kind. A weapon in the hands of a zombie has the force of the weapon times the weapon multiplier of the kind. When a melee blow takes health, the force minus the weight of the target is the surplus of the blow. Without a surplus the blow only hurts. An arrow and a spit never push, stagger or throw down.
- **Push.** A surplus moves the target away from the attacker at once, 0.4 u for each point and at most 2 u. When both stand at the same place, the target moves the way the attacker looks. The push stops where walking would stop: at the ends of the map, at a living portal for a survivor and at a finished wall for a zombie.
- **Stagger.** A surplus also makes the target stagger, 0.15 seconds for each point and at most 0.75 seconds. A staggering body can walk, but it begins no strike, heavy blow, shove, shot or spit, and it loses a blow that it was winding up. When it is hit again, the later end counts.
- **Knockdown.** A surplus of 3 or more throws the target down. A target with less than 10 stamina is thrown down by every melee blow that takes health. The body lies for 0.8 seconds and needs 0.6 seconds to stand up. In this time it does not move, jump, attack, eat or work; a drawn bow comes down and an open bag closes. The player can still move items inside the gear of the survivor, but it takes nothing from the stash, a body, a pile or another survivor, puts nothing there and drops nothing until it stands. It cannot open its bag in this time. Blows hurt a lying body as usual. While a body lies or stands up, and for 1.5 seconds after that, no blow and no shove pushes it, staggers it or throws it down again.
- **Who is never pushed.** Structures, portals and the archers of the towers and of the main building take no push, no stagger and no knockdown. A blow that kills does not push either; the dead body falls as in section 17.12.
- **Wind-up of a zombie.** Every melee blow of a zombie, against a survivor or a structure, begins with a wind-up. Its length is in the table of section 9.1. At its start the zombie turns to its target and pays the stamina. While it winds up it stands still and does not turn. The interval counts from the start of the wind-up, and the next blow begins only when the interval is over and the last blow has landed or was lost. Shots and spits have no wind-up.
- **Landing and miss.** The blow lands at the end of the wind-up. It hits only the target that it was meant for, and only when that target still lives, is not inside a building, stands in front of the zombie, is within the reach of the blow and is not behind terrain. Otherwise the blow misses: it does no damage and wears nothing. A survivor can therefore step away from a blow, or stop it with a hit that staggers the zombie. A lost or missed blow keeps its stamina cost and its interval. This replaces the older rule that a melee attack of a zombie hurts in the moment in which it begins. Strikes of survivors still hurt at once, except the heavy blow.
- **Heavy blow.** While the player holds "Heavy blow", a press of a hand button begins a heavy blow of that hand. It needs a usable melee weapon or an empty hand; a hand with a bow draws the bow as usual. The hand pays 2.5 times its stamina at once and waits 1.5 times its interval, counted from the press. The blow lands 0.4 seconds after the press on the nearest enemy in front of the survivor within the reach of that hand, or on a portal, or it misses. It lands only with what the hand held at the press. When the hand then holds something else, or its weapon broke, the blow is lost; its stamina and its wait stay. It does 1.5 times the damage and has 2 times the force. During the wind-up the survivor can walk, turn, jump, shove and strike with the other hand; the side in which it looks at the landing counts. A survivor has only one heavy blow in the air. The blow is lost when the survivor staggers, is thrown down, dies, goes inside a building or loses its player. A button that stays held does not repeat a heavy blow.
- **Shove.** A press of "Shove" turns the survivor to the mouse pointer and kicks. It works with any items in the hands. It reaches the nearest living enemies in front within 1.2 u that terrain does not hide, at most 3. A shove has the force 5 and pushes and staggers by the same rule as a blow, but it takes no health, wears nothing and never throws down. It costs 8 stamina, more with a heavy load as for every action, also when it reaches nobody. The next shove is possible after 0.9 seconds; the hands do not wait for it. A shove lets a drawn bow down and closes an open bag. It does nothing to portals and structures. A staggering or lying survivor, or one inside a building, cannot shove.
- **Characters without a player.** Camp survivors without a player and zombies use neither the heavy blow nor the shove. Force, weight, stagger and knockdown apply to them as to everybody.

| Rule of a hit | Value |
| --- | --- |
| Weight of a survivor | 2 |
| Push for each point of surplus | 0.4 u |
| Longest push | 2 u |
| Stagger for each point of surplus | 0.15 s |
| Longest stagger | 0.75 s |
| Surplus that throws down | 3 |
| Stamina below which every blow throws down | 10 |
| Time on the ground | 0.8 s |
| Time to stand up | 0.6 s |
| Steady time after standing up | 1.5 s |
| Share of health at which wounds show | 35% |
| Heavy blow: force | 2 times |
| Heavy blow: damage | 1.5 times |
| Heavy blow: stamina | 2.5 times |
| Heavy blow: interval | 1.5 times |
| Heavy blow: wind-up | 0.4 s |
| Shove: force | 5 |
| Shove: reach | 1.2 u |
| Shove: stamina | 8 |
| Shove: interval | 0.9 s |
| Shove: most targets | 3 |

- **Controls.** "Heavy blow" (Ctrl, held) and "Shove" (F) are actions of the controls page of section 17.10 and can be changed. Ctrl is also a part of the quick transfer; that one works in the inventory only, and the heavy blow in the world only. A stored file of controls without the two actions gets their defaults; when another action in that file already uses F, the shove stays without a key until the player sets one.
- **HUD.** The action row has a tile for the shove beside the two hands. It shows the current button and the wait for the next shove. The tile of a hand shows "Heavy" with a bar that fills during the wind-up, and then the longer wait. All three tiles show "Staggered" or "Down" while the survivor is in that state. A refused press says why: "Attack cooling down.", "Not enough stamina to attack.", "Shove cooling down.", "Not enough stamina to shove.", "Staggered. Wait a moment." or "Knocked down. Wait until you stand."
- **Two switches.** The start menu and the in-run menu have the page "Picture" with the switches "Blood" and "Hit pause and camera kick". Both are on at first. They act at once, belong to the player's computer and are saved there in their own file, apart from saves and from the host.
- **Motion.** A zombie draws its arm back until just before the blow lands, so a player can see it coming. A heavy blow is held back and then released. A body that is hit moves with the blow: the head for a punch, the belly for a thrust, the whole trunk for a swing, and forward for a blow from behind. A staggering body stumbles. A blow from the front throws a body on its back and one from behind on its face, and it stands up from there; there are five falls and four ways to rise. Everybody sees the same fall.
- **Wounds are only shown.** A character with at most 35% of its health left shows its wounds: a zombie drags a leg, and a survivor bends and presses an empty hand to its side. This changes neither speed nor any other value.
- **Blood.** Every hit that takes health throws drops of blood away from the blow, dark ones from a zombie, red ones from a survivor and the acid color from a bloater. Worn armor lets less through. Drops that fall leave spots on the ground for 26 seconds, and the weapon and the body that was hit keep stains that fade within 80 seconds. At most 220 drops fly and 120 spots lie at the same time. A shove draws no blood. Blood is a picture: it takes no health, and no wound bleeds on. It never hides or deletes loot. Bodies are never cut apart.
- **Sparks and dust.** A blow on plated armor or a helmet throws sparks, one on improvised armor dust, and one on clothes a few threads. Armor that has broken counts as clothes.
- **Hit pause and camera kick.** When a hit staggers, throws down or kills, the pictures of both characters stand still for 0.07 seconds and then catch up. A hit within 9 u of the player's own survivor also moves the picture by at most 5 px for 0.15 seconds. Neither changes the time or a place in the game.
- **Sounds.** Heavy blows, the kick and its hit, a body that falls to the ground, the effort of standing up and blood have their own sounds. The voice of a zombie sounds at the start of its wind-up, and the blow at its landing. A helmet sounds like metal. Without blood there is no sound of blood. The sound generator computes all of them; nothing comes from a recording.
- **Only on this computer.** Each computer draws the effects of a fight for itself from the published hits. They are not sent and not saved, so single drops can differ between players.
- **Nothing new is saved.** Stagger, knockdown, a blow in the air and the wait for a shove are kept only while the run is open, like a drawn bow. In a loaded run nobody is staggered, lies down or winds up.
- **Network.** The LAN protocol has version 10, and the search for games in the LAN asks with `KZ10?`. This replaces version 9 and `KZ9?` in 17.14. An attack request can ask for a heavy blow of its hand, and there is a new request for the shove. The public state of a character has its last hit for one second (time, kind of blow, side, effect, push), a fall with its end, a blow that winds up with its landing, a heavy strike, the last shove, and whether the wounds show. The private state of a player has the ends of its stagger and its fall, the wait of the shove and the heavy blow in the air. Computers with different protocol versions cannot play together.
- **Unchanged.** Damage, reach, intervals and stamina costs of the normal attacks, the draw and the flight of an arrow, armor and wear, the limits on how many zombies strike one target, the priorities of zombies, the rule that friends do each other no harm, the save format and the list of items.

### 17.16 Saves, run settings and frozen configuration (2026-12-29, phase 9)

Requested by the creator, who made these decisions on 2026-12-28. The [phase specification](../../.planning/phases/09-persistence-and-complete-player-experience/09-SPEC.md) has them in full. This amendment brings the older text above to them. The tables of sections 12.2 and 13.1 and the scenarios A-42, A-43 and A-46 have the current text.

- **A run keeps its configuration.** A run is played to its end with the configuration it was started with. Every save holds this configuration, and a loaded run uses it. Changed files and changed settings count for new runs only. This replaces "Current host configuration applies on new-run start and on loading existing saves" in section 11.2. The rules below that sentence apply only when a save of an older format is converted. Guests use the rules of the host's run, also the forces, the weights and the times of a fight of section 17.15.
- **Run settings.** The host can change six values before a new run (D-01, U-04). The first night with a wave is 1 to 30. The day lasts 1 to 30 minutes and the night 2 to 30 minutes, both in steps of half a minute. There are 1 to 30 days between two stages. One percentage changes the size of the night waves and one the size of the retaliation waves, each 10 to 200 in steps of 10; a typed percentage may be any whole number in between. The ranges are fields of the session file. A scaled number of zombies is rounded to the nearest whole number and is never below 1. Day and night may last up to 1,800 seconds, every other duration up to 600. A loaded run shows its values, and they cannot be changed.
- **Autosaves and the exit save.** The game writes one autosave at each dawn, and each run keeps its latest three (D-05). A normal exit writes the exit save. The next exit of the same run replaces every exit save that is not further in the run, so a run normally has one, and it does not count among the three. The session file sets the number of kept autosaves and can turn the save at dawn off. The exit save has no switch. This replaces "Autosave at dawn and on normal session exit" in section 11.1.
- **No save of a defeat.** A defeat writes no save, and leaving the defeat screen writes none (D-08). Earlier saves stay. A victory is saved as before. This replaces "A defeated or victorious exit may save that terminal/continued state" in section 11.1.
- **Older saves and old layouts.** Every save of an older format of the same major release loads (D-06). The game converts a copy and leaves the file as it was. A layout that does not fit any more comes only from such a save; sections 5.6 and 11.1 apply to it.
- **Session file.** The session file holds the participant limit (1 to 4), the time until a connection counts as lost (3 to 60 seconds), the time to join (5 to 120 seconds) and the number of kept autosaves (1 to 100). The limit and the autosaves belong to the run. The two times belong to the computer that waits.
- **What a configuration file holds.** A configuration file holds only values that the game reads. A sentence about a rule, or a field that can hold only one value, is no setting. It stands here and in the field documentation (U-06). This adds to section 12.2.
- **No display settings.** The game has no setting for window mode, resolution or interface scale. It stays readable at 1280×720 and 1920×1080. This replaces the first three of the "Proposed presentation settings" in section 13.2 and closes the open point of section 17.6.
- **Settings of a profile.** Sound volumes, buttons and the two switches of the page "Picture" belong to the profile of the player (U-14). A save or a host changes none of them. A profile without own settings first gets a copy of those the computer had. This replaces "belong to the player's computer" in the text about the two switches in section 17.15. In the start menu the three pages stand under "Settings".
- **Hosting without a lobby.** The run settings screen takes the place of the lobby (Rec-5). A hosted session is visible on the LAN from Start on, and others join while the world runs.
- **Network.** The LAN protocol has version 11. This replaces "The LAN protocol has version 10, and the search for games in the LAN asks with `KZ10?`" in section 17.15. The search asks with `KZ?`, without a number, so the list can show a game of another version and say why nobody can join it.
- **Hands in a save.** A save holds the last strike of each hand, so each hand waits after a load as long as it would have waited without it. A drawn bow is let down in the save: no arrow leaves it and none is lost. This replaces "The save format does not change" in section 17.14, and "the save format" in its list of unchanged things.
- **A fight in a save.** A save holds what a fight still does to a body: the end of a stagger, a fall with its time and its side, the blow that a zombie winds up, and the last shove of a survivor. So nobody stands up at once, stops a blow or shoves again without a wait by saving and loading. A heavy blow in the air is lost by a load, because nobody holds the button any more after a load; its stamina and its wait stay. The pictures of a fight are not saved. This replaces "The save format does not change" and the paragraph "Nothing new is saved" in section 17.15, and "the save format" in its list of unchanged things.
- **Three warnings.** Damage, approaching night and a lost connection are visible with a panel open and without sound. Retaliation has no warning, as section 17.7 says (U-03).
- **Unchanged.** Unlimited manual saves, the failure rules of section 11.1, section 13.4, the stage table and all prices.
