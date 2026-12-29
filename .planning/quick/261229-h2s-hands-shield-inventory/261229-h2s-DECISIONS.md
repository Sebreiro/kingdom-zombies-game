# Quick task 261229-h2s: decisions made without the creator

Run: the quick task started by hand on 2026-12-29 with the instruction to work autonomously until it is finished.
Rule: docs/workflow/unattended-decisions.md

## U-01: Two actions replace "Attack"
- **Step:** plan
- **Kind:** design
- **Question or problem:** How the two mouse buttons reach the two hands, and what happens to a changed "Attack" button
- **Options:** fixed mouse buttons; two actions that the player can change like every other
- **Chosen:** "Right hand" (left mouse button) and "Left hand" (right mouse button), both in the controls list. A stored "Attack" button is read as "Right hand".
- **Follow-up:** none

## U-02: Each hand acts alone and has its own interval
- **Step:** plan
- **Kind:** design
- **Question or problem:** Section 4.2 lets one input swing both weapons together with the slower interval
- **Options:** one interval for the body, so two weapons take turns; one interval for each hand
- **Chosen:** One for each hand. Both buttons together give what one input gave before, and a quick knife no longer waits for a slow bat. An empty hand punches. Characters without a player keep the old rule: one attack with both hands, the slower interval, the sum of the stamina.
- **Follow-up:** none

## U-03: "Cancel shot" is an action of its own, and the arrow hand cancels too
- **Step:** plan
- **Kind:** design
- **Question or problem:** Which button cancels a drawn bow
- **Options:** only the button of the other hand; only a key of its own; both
- **Chosen:** Both. The action "Cancel shot" has the key Q and can be changed. The button of the hand that holds the arrows has no other use while the bow is drawn, so it lets the string down as well.
- **Follow-up:** none

## U-04: The wooden shield
- **Step:** plan
- **Kind:** design
- **Question or problem:** What the shield is, how it blocks, what it costs and where it comes from
- **Options:** always active when held; active only while its button is held
- **Chosen:** Item IT-31, 2×2 cells, 2 kg, durability 100, for either hand. While the button of its hand is held it is up. A raised shield stops every arrow and spit of an enemy that would hit the survivor and flies against the side the survivor faces. Each stop costs 5 stamina and 1 durability; without the stamina, or with a broken shield, the projectile hits as before. A survivor with a raised shield does not sprint. The other hand can strike meanwhile. The workshop makes a shield from 3 wood in 60 seconds, and the starting stash holds five, like the other gear.
- **Follow-up:** balance review by the creator

## U-05: A shield stops spit as well, and no melee strike
- **Step:** plan
- **Kind:** scope
- **Question or problem:** The creator named arrows only
- **Options:** arrows only; all projectiles; melee too
- **Chosen:** All projectiles of enemies: arrows and spit. Melee strikes are not stopped; that would change the balance of every fight and was not asked for.
- **Follow-up:** the creator may ask for melee blocking later

## U-06: Characters without a player raise a shield by themselves
- **Step:** plan
- **Kind:** design
- **Question or problem:** Section 5.1 gives players, recruits and zombies the same item rules, and a recruit has no button
- **Options:** a shield does nothing in the hand of a recruit; it is up by itself
- **Chosen:** A character without a player holds a usable shield up while an enemy is within 16 u and it does not strike. Nobody takes a shield by itself: recruits get one only from a player, and no zombie loadout has one.
- **Follow-up:** none

## U-07: Words of the new item facts
- **Step:** plan
- **Kind:** design
- **Question or problem:** How the details name stamina and health
- **Options:** one word and a number; a number with what it is for
- **Chosen:** "Stamina 7 per strike", "Stamina 6 per shot" and "Stamina 5 per block" for weapons, the bow and the shield; "Health +8" and "Stamina +15" for food.
- **Follow-up:** none

## U-08: "Durability" is a change of the words, not of the stored names
- **Step:** plan
- **Kind:** scope
- **Question or problem:** How far "condition" is replaced
- **Options:** every text a player reads; also the names in the content files, the saves and the network rows
- **Chosen:** Every text a player reads and the documents that describe it. The names inside content files, saves and network rows stay, so no save and no content checksum changes for the word alone.
- **Follow-up:** none

## U-09: The inside of the main building is a dark picture behind the openings
- **Step:** plan
- **Kind:** bug
- **Question or problem:** The pictures of the main building have holes at doors and windows, and the backdrop shows through
- **Options:** paint the holes shut in the picture; draw a dark inside behind the picture
- **Chosen:** A dark inside behind the picture, so doors and windows keep their depth and every tier and damage state is covered.
- **Follow-up:** none
