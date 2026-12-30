# Quick task 261230-0l7: decisions made without the creator

Run: the quick task started by hand on 2026-12-30 with the instruction to work autonomously until it is finished.
Rule: docs/workflow/unattended-decisions.md

## U-01: Built on the branch of pull request 63
- **Step:** plan
- **Kind:** scope
- **Question or problem:** Pull request 63 (a button for each hand, a shield) is ready to merge and not merged. It
  rewrites the attack code, the input, the HUD tiles and the network data that this task changes, and it replaces the
  one attack button that idea 15 ("hold the button for a stronger blow") was written for.
- **Options:** build on `origin/dev` alone and port everything when 63 is merged; wait for the creator to merge 63;
  branch from `origin/dev` and merge the branch of 63 into this branch first
- **Chosen:** Branch from `origin/dev` and merge the branch of 63 in. The task is then built and tested once, on
  the hand buttons it has to live with. Building on `dev` alone would mean a second port and a second full test run.
  Waiting would stop an autonomous run. Until 63 is merged, the pull request of this task also shows the changes of
  63, and it must be merged after 63.
- **Follow-up:** merge `origin/dev` into this branch when 63 or Phase 9 lands there, before the full tests

## U-02: A heavy blow is a held key plus the button of a hand
- **Step:** plan
- **Kind:** design
- **Question or problem:** Idea 15 said "hold the button for a stronger blow". With pull request 63 a held hand
  button strikes again and again, so holding can no longer mean a stronger blow.
- **Options:** a held key "Heavy blow" that turns the next press of a hand button into a heavy blow; one key that
  strikes heavily with a fixed hand; a long press that replaces the repeat
- **Chosen:** A held key, "Heavy blow" (Ctrl), together with the button of a hand. Each hand keeps its own button,
  as 63 decided, and the repeat of a held hand button stays.
- **Follow-up:** none

## U-03: One rule of force and weight for push, stagger and knockdown
- **Step:** plan
- **Kind:** design
- **Question or problem:** Ideas 8, 9, 11, 15 and 16 each name cases (a bat or a brute pushes, a knife does not, a
  heavy hit delays, a brute's blow throws down). The rules need numbers for every weapon and every body.
- **Options:** a table of cases for each effect; one force for each attack and one weight for each body
- **Chosen:** Force and weight. The cases the creator chose follow from it, a designer changes two columns, and a
  heavy blow with a heavy weapon also throws a light zombie down, so the player sees the falls of idea 11 in a
  normal fight and not only on survivors under a brute.
- **Follow-up:** none

## U-04: The amount of blood
- **Step:** plan
- **Kind:** design
- **Question or problem:** The creator chose idea 2 and did not say how much blood.
- **Options:** small sprays only; sprays, drops that stay and fade, and stains
- **Chosen:** All three, as idea 2 was written, with a switch in the settings that turns blood off. Limbs stay on:
  the content setting for dismemberment stays off.
- **Follow-up:** none

## U-05: The shove is a kick
- **Step:** plan
- **Kind:** design
- **Question or problem:** Idea 16 said "shove or kick". The hands of a player can hold weapons, a bow or a shield.
- **Options:** a push with a free hand; a kick
- **Chosen:** A kick. It needs no free hand, so it works with every combination in the hands, and it has its own
  key, "Shove" (F), its own wait and its own stamina price.
- **Follow-up:** none

## U-06: The numbers of force, weight and wind-up
- **Step:** design
- **Kind:** design
- **Question or problem:** The force-and-weight rule and the wind-up need a first number for every weapon and every
  kind of zombie.
- **Options:** derive force from damage; set each number by what the creator chose to see
- **Chosen:** Set numbers. Fists and knife 1, hammer and machete 2, club and axe 3, bat 4; a survivor weighs 2; a
  shambler 2, a runner 1, a brute 6 with fists of force 5. So a knife pushes nobody, a bat pushes a shambler a step,
  a brute's fist throws a survivor down. The wind-up is 0.25 s for the runner, 0.45 s for the shambler and 0.70 s
  for the brute. All of it is content (`combat.json`, `zombies.json`) and a first balance.
- **Follow-up:** the creator plays it and changes the columns

## U-07: Fight states are not saved, and the wire protocol is version 11
- **Step:** design
- **Kind:** design
- **Question or problem:** Stagger, lying on the ground, a blow in the air and the last hit last at most two
  seconds. Saving them needs a new save format.
- **Options:** save them; keep them in memory like the raised shield of pull request 63
- **Chosen:** In memory only. A loaded run has nobody down, staggered or winding up, and the save format does not
  change. The public state grows, so the wire protocol becomes version 11.
- **Follow-up:** Phase 9 (pull request 61) also asks for version 11; whoever lands second takes the next number

## U-08: Falls are authored motion, not the ragdoll
- **Step:** design
- **Kind:** design
- **Question or problem:** The game has a ragdoll for the dead. A thrown-down body must get up again, in step with
  the host's times, and keep its weapons.
- **Options:** reuse the ragdoll; authored clips
- **Chosen:** Authored clips from the rig generator: five falls and four ways to get up, picked from the
  character's ID and the time it went down, so every machine shows the same fall. The ragdoll drops the items and
  cannot be undone, and it is not the same on two machines.
- **Follow-up:** none

## U-09: Wounds are shown only
- **Step:** design
- **Kind:** design
- **Question or problem:** Idea 6 says a badly hurt zombie limps and a hurt survivor holds their side. A limp could
  also slow the body down.
- **Options:** visual only; a slower walk as well
- **Chosen:** Visual only, as the idea was presented: the public state says "hurt" at 35 % health or less, and the
  rig limps or presses a hand to the side. No speed changes.
- **Follow-up:** none

## U-10: Two switches in the settings
- **Step:** design
- **Kind:** design
- **Question or problem:** Blood, the hit pause and the camera kick are matters of taste, and a camera that jolts
  makes some players unwell.
- **Options:** always on; one switch for blood only; a switch for blood and one for hit pause with camera kick
- **Chosen:** Two switches, both on at first: "Blood" and "Hit pause and camera kick".
- **Follow-up:** none

## U-11: A zombie's blow hits only the one it wound up at
- **Step:** 2
- **Kind:** design
- **Question or problem:** When the target of a blow in the air steps away, another person can stand in its place.
- **Options:** the blow hits whoever is in reach when it lands; it hits only the named target
- **Chosen:** Only the named target, with the hands the zombie holds at landing. Stepping away always works, and the
  contact places stay with the one who was aimed at. Landings of one step run in the order of the IDs, so a brute's
  push can make the next zombie miss.
- **Follow-up:** walking and fleeing people are missed often now; the balance is watched in the pictures and tests

## U-12: Smaller choices inside the core steps
- **Step:** 1 and 2
- **Kind:** design
- **Question or problem:** The design left cases open that the code has to answer.
- **Options:** as listed under Chosen, each against its opposite
- **Chosen:** A blow that kills only writes the hit record (the ragdoll takes over). Both hands of one strike hit
  before the pushes apply. At the same place the push follows the attacker's look. A staggered person may draw a
  bow or hold a shield, and only starts no blow. Moving items in the bag stays allowed while lying. A worker that
  lies earns no work. A zombie that lies or winds up does not leave by its portal until the blow has landed.
  Tower archers remember an attacker from the landing of its blow.
- **Follow-up:** none

## U-13: The helmet sounds like plate
- **Step:** 8
- **Kind:** design
- **Question or problem:** Idea 4 wants a clank off helmets. The helmet IT-18 sounded like light armour.
- **Options:** a new helmet sound; the existing plate sound for the helmet
- **Chosen:** The plate sound. The helmet is drawn as a metal shell, and the plate cue fits; no new cue.
- **Follow-up:** none

## U-14: The shield is gone from the fights, and the wire protocol is version 10
- **Step:** merge of pull request 63 after its shield was taken out
- **Kind:** scope
- **Question or problem:** The creator took the shield out of pull request 63, and its wire protocol is version 9
  again. This branch was built on the shield and had version 11 (U-07). The number that marks a hurt zombie stood
  behind the two numbers of the raised shields.
- **Options:** keep version 11 and the gap in the numbers; take version 10 and close the gap
- **Chosen:** Every rule, picture, test and note about a shield is gone, and the other fight rules stay as they were.
  The protocol has version 10, one above pull request 63. A hurt zombie has the number 128 in its row instead of 512.
  Where U-05, U-07 and U-12 name a shield or version 11, this decision replaces them.
- **Follow-up:** the creator will discuss the shield later; whoever lands after another protocol change takes the
  next number

## U-15: What the public state, the rig and the sounds decided inside their steps
- **Step:** 3, 6 and 8
- **Kind:** design
- **Question or problem:** The design left cases open that the code has to answer.
- **Options:** as listed under Chosen, each against its opposite
- **Chosen:** A survivor walks, turns, jumps and shoves freely while a heavy blow winds up, and the side faced at
  the landing counts. A lost connection cancels a heavy blow. A heavy blow never joins the other hand's strike as
  one blow. A shove marks lying bodies and hits no portal. Each body counts its hits, so every machine tells a new
  hit from an old one; a hit shows for one second. Other players see that a stagger began, not when it ends. A
  stumble ends earlier blows in the drawn motion. Arrows and spit keep the plain flinch. A hit on a lying body
  jolts it. Hurt zombies only limp, runners half as much. A body gets up into its guard. Arrows, spits and deaths
  also sound a blood splat. A heavy hit is 1.2 times as loud. Hits on one body at the same moment sound as one.
- **Follow-up:** none
