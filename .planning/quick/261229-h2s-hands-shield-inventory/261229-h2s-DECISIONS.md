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
- **Chosen:** Item IT-31, 2×2 cells, 2 kg, durability 100, for either hand. While the button of its hand is held it is up. A raised shield stops every arrow and spit that would hit the survivor and flies against the side the survivor faces. The rule does not ask who shot. Arrows of the own side fly through a survivor (section 4.2), so they never meet the shield. Each stop costs 5 stamina and 1 durability; without the stamina, or with a broken shield, the projectile hits as before. A survivor with a raised shield does not sprint. The other hand can strike meanwhile. The workshop makes a shield from 3 wood in 60 seconds, and the starting stash holds five, like the other gear.
- **Follow-up:** balance review by the creator

## U-05: A shield stops spit as well, and no melee strike
- **Step:** plan
- **Kind:** scope
- **Question or problem:** The creator named arrows only
- **Options:** arrows only; all projectiles; melee too
- **Chosen:** All projectiles that would hit the survivor: arrows and spit. The rule does not ask who shot; only projectiles of the other side can hit. Melee strikes are not stopped; that would change the balance of every fight and was not asked for.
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

## U-10: Two hands that strike together count as one blow
- **Step:** hands
- **Kind:** design
- **Question or problem:** Two buttons pressed at the same moment gave two strikes that began a few milliseconds apart, and the picture and the sound of one cut off the other
- **Options:** show only the later strike; count strikes that begin close together as one blow
- **Chosen:** A hand that begins a melee strike at most 50 ms after the other hand joins it. Everybody sees and hears one blow of both hands that began with the first hand. The joined blow is for the picture and the sound only: each hand waits only for its own interval, so two held hands with different weapons drift apart.
- **Follow-up:** none

## U-11: A weapon keeps its interval when it changes the hand
- **Step:** review
- **Kind:** bug
- **Question or problem:** The interval belonged to the hand alone, so a weapon moved to the other hand could strike again at once
- **Options:** leave it; let the weapon keep the interval of its last strike
- **Chosen:** A hand also waits while the weapon it holds is still inside the interval of its last strike.
- **Follow-up:** none

## U-12: The shield of a character without a player stays up while its other hand strikes
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** U-06 lowered the shield of a recruit for each strike, which makes it go up and down in every fight, while a player strikes with the other hand and keeps the shield up
- **Options:** keep U-06 as written; the same rule as for a player
- **Chosen:** The same rule as for a player. A character without a player holds a usable shield up whenever a living enemy is within 16 u; its strikes with the other hand do not lower it. This replaces the words "and it does not strike" of U-06.
- **Follow-up:** none

## U-13: What a stop costs and which shield takes it
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** Whether the load of the survivor changes the cost of a stop, and what happens with a shield in each hand
- **Options:** a flat cost; the cost scaled by the load like the stamina of a strike
- **Chosen:** Scaled by the load like the stamina of a strike, so every action follows one rule. With two raised shields the shield of the right hand takes the stop while it is usable, else the one of the left hand. A stopped arrow is gone and cannot be picked up again.
- **Follow-up:** balance review by the creator

## U-14: The count on a container counts what lies directly inside
- **Step:** inventory
- **Kind:** design
- **Question or problem:** What the mark on a filled container says
- **Options:** a dot; the count of everything inside, also inside nested bags; the count of the items directly inside
- **Chosen:** An orange plate with the count of the items directly inside, in the lower left corner of the icon. A stack is one item, things inside a nested bag are not counted, more than 99 shows "99+", and an empty container shows no plate. The details add "Holds nothing", "Holds 1 item" or "Holds N items".
- **Follow-up:** none

## U-15: One audio title keeps the word "condition"
- **Step:** shield item
- **Kind:** scope
- **Question or problem:** The title "Equipment condition reaches zero" in the audio actions pack is covered by the checksum of the creator's listening approval; changing it fails the audio check
- **Options:** change the title and write a new approval checksum; leave the title
- **Chosen:** Leave the title and the matching AU-05 line of the asset plan. A listening approval is the creator's, and no player reads this title.
- **Follow-up:** the creator can renew the listening approval if the title should change too

## U-16: Six workshop products in two rows, and a shield is combat gear for haulers
- **Step:** shield item
- **Kind:** design
- **Question or problem:** The workshop bench had room for five products, and haulers ranked the new shield with clothing
- **Options:** a sixth tile in one long row; three tiles in a row
- **Chosen:** Three product tiles in a row, two rows. Haulers take a shield home as combat gear, like weapons and armor.
- **Follow-up:** none

## U-17: A stop sounds like wood that is hit, with a sound the game already has
- **Step:** shield rule
- **Kind:** scope
- **Question or problem:** A stopped arrow needs a sound, and every sound file is covered by the creator's listening approval
- **Options:** a new sound file; a wood impact sound that exists
- **Chosen:** A wood impact sound that exists. No new sound file.
- **Follow-up:** the creator can ask for a sound of its own

## U-18: The raised state belongs to the item
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** What happens to a raised shield that moves to the other hand or is swapped for another one
- **Options:** the hand is up, whatever shield it holds; only the item that was raised is up
- **Chosen:** Only the item. A shield that comes into a hand is down until the player raises it.
- **Follow-up:** none

## U-19: A raised shield closes the bag, and a panel lowers the shield
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** Whether a player can hold a shield up with an open bag or panel
- **Options:** allow both together; one ends the other
- **Chosen:** One ends the other, as for a drawn bow. Raising closes an open bag, and an opening panel lowers the shield.
- **Follow-up:** none

## U-20: Holding a shield up counts as fighting
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** Which side a survivor with a raised shield faces, and what the sprint button does
- **Options:** turn into the direction of the walk; face the pointer as in a fight
- **Chosen:** It faces the pointer, so the player chooses the side that the shield covers. The sprint button gives a walk.
- **Follow-up:** none

## U-21: "Cancel shot" leaves the shield up
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** Whether the key that cancels a shot also lowers a shield
- **Options:** lower the shield too; only the bow
- **Chosen:** Only the bow. A shield comes down with the release of its own button.
- **Follow-up:** none

## U-22: The client asks again while the host and the button disagree
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** A request can be lost or refused for a moment, for example after a break of the connection, and then the shield does not follow the button
- **Options:** ask once; ask in every frame; ask again after the time of an answer
- **Chosen:** The client asks again every 500 ms, to raise the shield that a held button wants up and to lower the one that no button holds.
- **Follow-up:** none

## U-23: Words for a raised and a broken shield
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** What the HUD says about a shield
- **Options:** a picture; words
- **Chosen:** The hand tile and its tooltip say "Raised". The button of a broken shield gives the notice "Shield broken. It cannot be raised."
- **Follow-up:** none

## U-24: No notice for an attack by a shield hand
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** What a player reads when the hand with the shield is asked to attack
- **Options:** "That hand holds no weapon."; nothing
- **Chosen:** Nothing. The button of a shield hand asks for the shield and never for an attack, so no such notice appears. The host refuses an attack that names the hand, at no cost.
- **Follow-up:** none

## U-25: The shield of a character without a player is worked out at each read
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** Where the raised state of a recruit or a zombie comes from
- **Options:** store it and update it in each step; work it out from the people of the moment
- **Chosen:** Work it out. Nothing is stored or saved, and the picture and the rule cannot disagree. The rule is the same for hostile characters. An enemy inside a building does not count.
- **Follow-up:** none

## U-26: No fighting stance with a lowered or broken shield
- **Step:** shield rule
- **Kind:** bug
- **Question or problem:** The stance after a blow lifts both hands, so a lowered shield looked raised
- **Options:** leave it; no stance for such a character
- **Chosen:** No stance for a character that holds a shield which is down or broken.
- **Follow-up:** none

## U-27: The scenario `survivors.headless.shield` proves the shield
- **Step:** shield rule
- **Kind:** scope
- **Question or problem:** Which requirement and group the new scenario belongs to
- **Options:** a requirement of its own; COMBAT-02
- **Chosen:** It is row 7 of the headless group of Phase 6 and belongs to COMBAT-02, the requirement about the two hands.
- **Follow-up:** none

## U-28: The test mode `shield` puts the bowman on the free left side
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** The existing test modes have no shield, and terrain and figures stand on the right side of the survivor
- **Options:** change an existing mode; a mode of its own
- **Chosen:** A mode of its own. The bowman stands 2 u to the left, where nothing blocks the arrow, and a hostile figure with a shield stands on the right.
- **Follow-up:** none

## U-29: A held hand repeats by the private status
- **Step:** review
- **Kind:** bug
- **Question or problem:** The held button waited for the interval in the public row. After a joined blow that row shows the longer interval, and a guest whose view never showed the strike would stop striking
- **Options:** keep the public row; read the last strike of each hand from the private status
- **Chosen:** The private status. It has the begin and the end of the interval of each hand, so each held hand follows its own.
- **Follow-up:** none

## U-30: A stopped spit keeps its sound
- **Step:** shield rule
- **Kind:** design
- **Question or problem:** U-17 gives a stop the sound of wood, and a spit is no arrow
- **Options:** the sound of wood for both; the own sound of the spit
- **Chosen:** The own sound of the spit. Only a stopped arrow sounds like wood.
- **Follow-up:** none

## U-31: The splash of a stopped spit stays
- **Step:** review
- **Kind:** design
- **Question or problem:** A stopped spit still shows its splash, while a stopped arrow leaves no picture
- **Options:** remove the splash; keep it
- **Chosen:** Keep it. It is the picture of the spit ending, and it tells the player that the shield took it.
- **Follow-up:** none

## U-32: The host lowers the shields when the bag opens
- **Step:** review
- **Kind:** bug
- **Question or problem:** Only the client asked to lower the shields when the bag opened, so a changed client could look into the bag behind a raised shield
- **Options:** leave it to the client; let the host do it
- **Chosen:** The host does it, because the host decides. For the other panels the client still asks.
- **Follow-up:** none

## U-33: The survivor of a leaving player rests at once
- **Step:** review
- **Kind:** bug
- **Question or problem:** A survivor that passed to a waiting player in the same moment kept a raised shield. The review found the same older gap for a drawn bow and an open bag
- **Options:** repair the shield only; repair all three
- **Chosen:** All three. The survivor lets its string down, lowers its shields and closes its bag at once. The older gap is fixed here because the shield had the same one.
- **Follow-up:** none

## U-34: A press before the hand is ready strikes when it is ready
- **Step:** review
- **Kind:** bug
- **Question or problem:** A button pressed while its hand still recovered was refused, and holding it did nothing more
- **Options:** ask for a new press; strike when the hand is ready if the button stays held
- **Chosen:** Strike when the hand is ready if the button stays held. Known cost: a guest whose status arrives later than the world can send one request too many and then sees "Attack cooling down." once.
- **Follow-up:** none

## U-35: A death keeps the older order of the postures
- **Step:** review
- **Kind:** scope
- **Question or problem:** Whether a dying survivor also lets its string down and closes its bag at the moment its control ends
- **Options:** change the order for a death too; only lower the shields at once
- **Chosen:** Only the shields come down at once. The string and the bag settle after the death, as before.
- **Follow-up:** none

## U-36: A shield in the right hand is not drawn while its holder eats
- **Step:** review
- **Kind:** scope
- **Question or problem:** For about one second the picture shows the food in the right hand instead of the shield held there, and a raised shield still stops projectiles in that time
- **Options:** change the picture or the rule; leave it
- **Chosen:** Leave it. It is a known limit of the picture.
- **Follow-up:** none

## U-37: The content reader accepts a shield without wear
- **Step:** review
- **Kind:** scope
- **Question or problem:** The reader accepts `wear` 0, which would make a shield that never breaks
- **Options:** refuse 0; leave it
- **Chosen:** Leave it. The shipped value is 1.
- **Follow-up:** none

## U-38: A shield without a player does not cover arrows from far away
- **Step:** review
- **Kind:** design
- **Question or problem:** A character without a player raises its shield only within 16 u of an enemy (`raiseRangeUnits`), so an arrow from farther away is not stopped
- **Options:** a longer range; keep the range of U-06
- **Chosen:** Keep it as designed in U-06. The value is content and can be changed there.
- **Follow-up:** none

## U-39: Two asset cases failed in the final test pass
- **Step:** final test pass
- **Kind:** failure
- **Question or problem:** Two of the 53 asset cases failed on `5655cc8c`. `layouts.camp` refused its sample with `CAMP_BENCH_CONFIG`: the workshop of `camp-panels.json` still listed five products, but the game has six since the shield. `layouts.inventory` passed all its checks and then its process crashed at exit with 0xC000001D, the known engine defect "Finalizer crash at engine exit".
- **Options:** repair both and run the whole pass again; repair both and run only the failed and the affected cases again
- **Chosen:** Repair both and run only the failed and the affected cases again. The sample now lists `IT-31` as the sixth product. The camp case then failed once more, because its project had no `food-wildlife.json`, which the item details read since this task, and because it expected no fact on the shield tile. It now copies that file and expects "Stamina 5 per block". The harness scenes of the inventory, legacy stash, session, settings and audio cases collect and wait for finalizers when they leave the tree, as the camp and appearance scenes already did. No game code changed.
- **Follow-up:** none
