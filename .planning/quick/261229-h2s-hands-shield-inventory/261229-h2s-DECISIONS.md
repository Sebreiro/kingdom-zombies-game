# Quick task 261229-h2s: decisions made without the creator

Run: the quick task started by hand on 2026-12-29 with the instruction to work autonomously until it is finished.
Rule: docs/workflow/unattended-decisions.md

The missing numbers were decisions about the shield. They can be read on the branch `feature/261229-h2s-shield` (see U-40).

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

## U-07: Words of the new item facts
- **Step:** plan
- **Kind:** design
- **Question or problem:** How the details name stamina and health
- **Options:** one word and a number; a number with what it is for
- **Chosen:** "Stamina 7 per strike" and "Stamina 6 per shot" for weapons and the bow; "Health +8" and "Stamina +15" for food.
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

## U-14: The count on a container counts what lies directly inside
- **Step:** inventory
- **Kind:** design
- **Question or problem:** What the mark on a filled container says
- **Options:** a dot; the count of everything inside, also inside nested bags; the count of the items directly inside
- **Chosen:** An orange plate with the count of the items directly inside, in the lower left corner of the icon. A stack is one item, things inside a nested bag are not counted, more than 99 shows "99+", and an empty container shows no plate. The details add "Holds nothing", "Holds 1 item" or "Holds N items".
- **Follow-up:** none

## U-15: One audio title keeps the word "condition"
- **Step:** inventory
- **Kind:** scope
- **Question or problem:** The title "Equipment condition reaches zero" in the audio actions pack is covered by the checksum of the creator's listening approval; changing it fails the audio check
- **Options:** change the title and write a new approval checksum; leave the title
- **Chosen:** Leave the title and the matching AU-05 line of the asset plan. A listening approval is the creator's, and no player reads this title.
- **Follow-up:** the creator can renew the listening approval if the title should change too

## U-29: A held hand repeats by the private status
- **Step:** review
- **Kind:** bug
- **Question or problem:** The held button waited for the interval in the public row. After a joined blow that row shows the longer interval, and a guest whose view never showed the strike would stop striking
- **Options:** keep the public row; read the last strike of each hand from the private status
- **Chosen:** The private status. It has the begin and the end of the interval of each hand, so each held hand follows its own.
- **Follow-up:** none

## U-33: The survivor of a leaving player rests at once
- **Step:** review
- **Kind:** bug
- **Question or problem:** A survivor that passed to a waiting player in the same moment kept a drawn bow and an open bag. This gap is older than this task
- **Options:** leave it; repair both
- **Chosen:** Repair both. The survivor lets its string down and closes its bag at once.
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
- **Options:** change the order for a death too; keep it
- **Chosen:** Keep it. The string and the bag settle after the death, as before.
- **Follow-up:** none

## U-39: Two asset cases failed in the final test pass
- **Step:** final test pass
- **Kind:** failure
- **Question or problem:** Two of the 53 asset cases failed on `5655cc8c`. `layouts.camp` refused its sample with `CAMP_BENCH_CONFIG`, because the sample had not followed a change of the workshop products that is taken out again (U-40). `layouts.inventory` passed all its checks and then its process crashed at exit with 0xC000001D, the known engine defect "Finalizer crash at engine exit".
- **Options:** repair both and run the whole pass again; repair both and run only the failed and the affected cases again
- **Chosen:** Repair both and run only the failed and the affected cases again. The camp case then failed once more, because its project had no `food-wildlife.json`, which the item details read since this task. It now copies that file. The harness scenes of the inventory, legacy stash, session, settings and audio cases collect and wait for finalizers when they leave the tree, as the camp and appearance scenes already did. No game code changed.
- **Follow-up:** none

## U-40: The shield is taken out for now
- **Step:** after the final test pass
- **Kind:** scope
- **Question or problem:** The creator decided on 2026-12-30: "remove shield for now. It is not what I wanted. We will discuss it later."
- **Options:** none; this is the creator's decision
- **Chosen:** The shield was taken out of the code, the content, the tests and the documents. The LAN protocol has version 9 again. Everything else of this task stays. The finished shield work is kept on the branch `feature/261229-h2s-shield`.
- **Follow-up:** the creator will discuss the shield later
