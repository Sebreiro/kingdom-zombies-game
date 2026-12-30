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
- **Replaced in part by U-14:** the shield it names is gone.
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
- **Replaced in part by U-14:** the protocol has version 10, not 11.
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
- **Replaced in part by U-14 and U-21:** the shield is gone, and a lying survivor moves items only inside its own gear.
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

## U-16: What the controls, the HUD and the settings decided inside their step
- **Step:** 4
- **Kind:** design
- **Question or problem:** The design named the keys and the two switches, not where they live or how a refused
  press behaves.
- **Options:** as listed under Chosen, each against its opposite
- **Chosen:** The two switches have a settings page of their own, "Picture", and a file of their own,
  `picture.json`; the sound page is about volumes, and `preferences.json` is rewritten whole by the sound code. A
  heavy press that the host refuses is not sent again; the player presses again. The host does not tell why it
  refuses, so the HUD names the reason from the state of the own survivor (staggered, down, out of stamina). The
  tile of the shove is as wide as a hand tile. A stored controls file from before gets the defaults of the two new
  actions; when another action already uses F there, the shove stays without a key until the player sets one.
- **Follow-up:** none

## U-17: What the effects decided when they met real hits
- **Step:** 7
- **Kind:** design
- **Question or problem:** The public state names a hit, not the lost health, the attacker or the place on the body.
- **Options:** publish more state (a new wire field for each) or work it out from what is published; chosen: work it
  out, so the protocol stays at version 10.
- **Chosen:** The amount of blood comes from the damage that `combat.json` and `zombies.json` give for the blow,
  not from the real lost health. The attacker is the nearest enemy whose blow was due at the hit; without one the
  hit still shows and only the weapon stays clean. A shove gives no blood, stain or sparks, only dust on clothes. A
  stained weapon in the bag stays remembered for its owner and goes on fading; on the ground or with another owner
  it is clean. The strongest stain covers about half of the clothes (the pictures showed a zombie brown all over
  after five blows). The sound of a hit asks the same place on the body as the picture, so the clank and the
  sparks agree. The kick lands 50 ms after its start in sound and picture (was 140), because that is what the rig
  draws. A hit first seen more than 250 ms late (a joining player) is silent and shows nothing.
- **Follow-up:** none

## U-18: The size limit of `presentation.json` and other choices of the documents step
- **Step:** 9
- **Kind:** problem
- **Question or problem:** `presentation.json` carries its own field documentation and stood 2 KiB below the limit
  of 1,048,576 bytes for a content document. The new numbers of the blood did not fit.
- **Options:** (a) a larger limit for this one file; (b) a new small content file for the fight numbers; (c) cut
  the documentation in the file.
- **Chosen:** (a): `presentation.json` may have 2,097,152 bytes, as `assets/ui/InspectionTheme.tres` already may.
  `content/packs/common.json` already had this higher limit; every other document keeps 1,048,576. `ContentPack.DocumentLimit` and its twin in `data-foundation.cjs` hold the
  bound, with tests at the bound. Two files of the inspection hub and the data reader got the matching small edit.
  Smaller choices: two new authoring commands (`data-campaign.cjs --author-schemas`, `text-data.cjs
  --author-support`) write the stored checksums, and [261230-0l7-NOTES-pins.md](261230-0l7-NOTES-pins.md) is the
  recipe; the keyboard check of the menus counts the Picture button; the details of the game guide moved to
  `hands-and-items.md`, because the guide has a limit of 16,384 bytes; `CampaignTableLimitsTests` accepts a
  refusal that names only the field for force and impact, because that reader gives no limits.
- **Follow-up:** none. When the file grows again, option (b) is the next step.

## U-19: The fight page of the hub and the scenarios
- **Step:** 9
- **Kind:** design
- **Question or problem:** The inspection hub cannot reach the rules of the core, and the 180 required assets are a
  fixed list.
- **Options:** (a) a new required asset; (b) a world view with an ID of its own beside the four others.
- **Chosen:** (b): `world.fights` is a fifth world view and no obligation changes. The page gives a public world
  made by hand to the real figures, effects and sounds; its numbers come from `combat.json` and `zombies.json`. It
  opens paused and silent, and a picked situation starts at once. One fixture with a lone shambler beside a group
  serves four scenarios. The driver of the packaged game compares the places on the clothing sheet in hundredths
  of a pixel, because the rig generator now cuts clothing where the art is and the places can lie between pixels.
  The five resources the page loads first are kept for the hub session (`HubResources.Keep`), as the engine defect
  of reused wrappers asks.
- **Follow-up:** none

## U-20: One timeout of the LAN fight scenario without a known cause
- **Step:** 9
- **Kind:** problem
- **Question or problem:** `survivors.headless.lan-fight` once stopped with `SUBJECT_TIMEOUT input ack host key`
  about five seconds after its start. The frames show a normal start and then no answer of the host. The next run
  of the same files passed.
- **Options:** (a) raise the limit; (b) leave the test as it is and watch it in the full run.
- **Chosen:** (b). A test is not weakened for a cause nobody knows.
- **Follow-up:** see the result of the full test run in the summary.

## U-21: Rules that the review of the fight rules changed
- **Step:** 11
- **Kind:** design
- **Question or problem:** A fresh review found that a heavy blow was paid at the press with what the hand held
  then, and landed 0.4 seconds later with what the hand held at that moment. A player could press with an empty
  hand, move a bat into it and land a bat blow for the price of a fist. It also found that a survivor on the ground
  could loot and use the stash, and that the host answered "accepted" to a bag it kept closed.
- **Options:** (a) pay again at the landing for the new weapon; (b) end the heavy blow when the hand changes;
  (c) leave it. For the survivor on the ground: refuse every item move, or only those that reach outside its gear.
- **Chosen:** (b): a heavy blow lands only with what the hand held at the press (or with a hand that is still
  empty). Otherwise it is lost without a hit and without wear, and its stamina and its wait stay. A survivor on the
  ground moves items only inside its own gear; it takes nothing from the stash, a body, a pile or another survivor,
  puts nothing there and drops nothing, and it cannot open its bag. The host answers these with a refusal, the
  inventory says "Knocked down. Wait until you stand.", and the key opens no bag window. The specification 17.15
  says both rules.
- **Follow-up:** none

## U-22: Smaller choices of the review fixes
- **Step:** 11
- **Kind:** design
- **Question or problem:** The three reviews named defects whose fix needs a choice.
- **Options:** as listed under Chosen, each against its opposite
- **Chosen:** A zombie whose weapon is faster than its wind-up (a brute or a bloater with a knife) keeps its blow in
  the public state until 0.4 seconds after the landing; the balance is unchanged. The numbers of a heavy blow are
  refused at loading when they could make a save that does not load (damage above 10,000 or a wait above 600
  seconds). A stumble stays drawn for its whole length when a weaker hit follows, and a pushed body finishes its
  way. A joining player counts the first hit on each body as one hit. A hit body is free of the animation budget
  for the length of its reaction, not for a full second. The sound asks the same attacker as the picture. The
  camera kick never moves the world down, so no sky shows under the hills, and it starts at most 50 ms after its
  hit. Known and left as they are: when both hands of the host hit a body in its very first drawn state, one hand
  shows; when a stagger and a weaker hit land in two different steps between two states a machine receives, only
  the last one is drawn.
- **Follow-up:** none

## U-23: The fight scenarios repeat a round that lost a race with the clock, and the start of a run has its own limit
- **Step:** 11
- **Kind:** problem
- **Question or problem:** Three of the new scenarios had to do several things within one wind-up of 0.4 to 0.7
  seconds and failed for good when the test was late, although the game was right. The LAN fight scenario once
  ended with `SUBJECT_TIMEOUT input ack host key` (U-20): the focus, Enter down and Enter up shared one limit of 5
  seconds, and the host cannot answer while it starts a run. Measured without a window on a busy computer, a start
  takes 1.7 to 4.8 seconds on the base branch and 1.8 to 5.8 seconds on this branch (10 starts each), so this
  change did not slow it in a way that counts.
- **Options:** (a) raise the limits; (b) repeat only what lost a race with the clock, keep every assertion about the
  game, and give the start of a run a limit and a name of its own.
- **Chosen:** (b). A round that was late is repeated at most three times and named in the output as `LATE ROUND`;
  every assertion stays for the round that counts. Each key has its own limit. The start of a run may take 12
  seconds, about twice the slowest measured start, and fails as `RUN_START_SLOW`. A failed write of an input
  answer is written again in the next frames. The window scenario of a staged fight now needs blood drops or spots
  in the draw record at its picture `fight-down`, not only an effect layer. The hub situation "Blow on a helmet"
  needed no change: a punch always goes to the head.
- **Follow-up:** none. U-20 is closed by this.

## U-24: A test stand-in strikes as a person, at once and without a wind-up
- **Step:** 12
- **Kind:** problem
- **Question or problem:** `survivors.headless.lifecycle` failed in the first full run with `SUBJECT_TIMEOUT the
  strike of the attacker sounds`. The hostile stand-ins of the older scenarios (`fixture.melee-a`, `-b`,
  `fixture.bow`, `fixture.camp.melee`, `.ranged`) strike through the same command as a person, so their blow has
  no wind-up. The body and the sound took every hostile blow without a wind-up for a cancelled zombie blow and
  showed and played nothing.
- **Options:** (a) give the stand-ins a wind-up in the rules; (b) change the scenario; (c) let the picture and the
  sound know a stand-in and treat its blow as that of a person.
- **Chosen:** (c). The fault was in the game's picture and sound, so the scenario stays as it is. A hostile among
  the actors of a run, where no zombie is, carries the new mark `StandIn`. Its blow is drawn and sounds at once.
  Every melee blow of a zombie still winds up. `StandInBlowTests` proves both.
- **Follow-up:** none.

## U-25: Two smaller repairs after the first full run
- **Step:** 12
- **Kind:** problem
- **Question or problem:** (1) `basic.headless` failed with `SUBJECT_TIMEOUT Enter on Controls shows the buttons`:
  its menu walk did not know the new entry "Picture" between "Sound" and "Controls". (2)
  `asset-pipeline.data.items-combat` failed with `DATA_INVALID ... /impact/heavy ... SOURCE_CROSSWALK`: the field
  schema still quoted the heavy blow rule of the specification as it was before U-21 changed it.
- **Options:** for each, only one: follow what the game and the specification now say.
- **Chosen:** (1) The scenario walks one entry further and checks that it passes "Picture". (2) The schema quotes
  the current line of section 17.15. No other stored quote in the content schema or the configuration was stale.
- **Follow-up:** none.

## U-26: Four campaign cases judged by the rule before section 17.15
- **Step:** 12
- **Kind:** problem
- **Question or problem:** `campaign.headless.nights`, `.defenders`, `.archetypes` and `.defeat` failed in the
  first full run. Was the game wrong, or the judge? The causes, with the numbers of the run, are in
  `261230-0l7-NOTES-campaign-repairs.md`. In all four the game followed section 17.15 and the judge still expected
  that a blow hurts in the moment in which it begins and that no blow moves anybody: a runner was pushed 0.8 u by
  a club; a blow was still shown 400 ms after its landing (U-22) while its place was already free; a brute's blow
  began before a span and landed inside it; a survivor was pushed out of the reach of the club after two hits.
- **Options:** (a) widen the limits of the judges; (b) give the judges the missing facts and keep every limit.
- **Chosen:** (b). The audit of a zombie (DEBUG only, not saved, not sent) now tells the sum of its pushes and the
  beginning, target and end of interval of its last melee blow. The walk check takes exactly the pushed way off
  and keeps the speed limit. The contact limit counts a blow for its real interval and at its real target, which
  is stricter than before. A loss of health is explained only by a blow that lands in that span. In the defeat
  cases the survivor walks back when the club does not reach him; the limit of 12 blows stays. Two timing faults of
  the archetypes driver showed in repeated runs and were repaired too: a bloater's burst now stops the player's
  other walks, and the last portal call may be at 290 s instead of 280 s, because the camp is sometimes ready 13 s
  later, before any zombie exists. The end at 590 s and everything the case must see are unchanged;
  `08-SCENARIOS.md` names the new time.
- **Follow-up:** none.

## U-27: `dev` merged without a file change after pull request 63 was merged there
- **Step:** 12
- **Kind:** question
- **Question or problem:** The creator merged pull request 63 into `dev` as one commit (`4a447099`). This branch was
  built on that pull request (U-01), so pull request 64 showed its changes too.
- **Options:** (a) rebase this branch onto `dev`; (b) merge `dev` and keep the files of this branch.
- **Chosen:** (b). The files of `dev` are exactly those of pull request 63's last commit (`56780202`), which this
  branch contains, so the merge changes no file and rewrites no pushed history. Pull request 64 now shows only the
  fight changes.
- **Follow-up:** none.

## U-28: The repaired campaign judges were reviewed and made stricter again
- **Step:** 12
- **Kind:** problem
- **Question or problem:** A fresh reviewer read the repairs of U-24 to U-26. The mark of the stand-ins, the basic
  scenario and the counter of the pushes were clean. Three places of the campaign judges were weaker than needed: a
  blow that was cancelled after its record could still explain a loss of health; a push of any size explained
  itself; and no self-test cancelled the blow of a living zombie. One place could refuse a right run: a point
  between two audit rows when two hits pushed a zombie out and back.
- **Options:** (a) leave it, because all cases pass; (b) give the judges the facts and close the gaps.
- **Chosen:** (b). The audit of a zombie also tells its number of hits and, for its last blow, the planned landing
  and the time at which it landed; a cancelled blow has neither. Only a landed blow explains a loss or a harm. Each
  new hit explains a push of 2 u at most, the maximum of the content, and a push without a new hit fails. The new
  self-tests fail on the judges before this repair. The details are in `261230-0l7-NOTES-campaign-repairs.md`.
- **Follow-up:** Two doubts stay and are written there: a blow whose zombie is hit in the air and attacks again or
  dies before the audit is read the next time (at most 100 ms later) counts with its planned landing when no
  complete record shows that hit; and the walk back in `dieByClub` of the LAN outcome case is not checked, which
  can cost one of its twelve blows.

## U-29: The window fight case had three faults of its own when it first ran in a window
- **Step:** 12
- **Kind:** problem
- **Question or problem:** `survivors.solo.fight` ran in a game window for the first time in the full run. It stopped
  at its first picture, because it waited for the aiming cross, and a survivor with a bat shows none: the cross
  belongs to a bow. A reviewer then found two more faults in the same scenario: it waited for the record of a
  wind-up to go away, which never happens, since the record stays until the next blow; and its picture of the raised
  arm accepted a blow that had already landed.
- **Options:** (a) drop the two pictures; (b) repair the scenario so that it asks for what the game shows.
- **Chosen:** (b). The first picture waits for the hint line and the two zombies, without the cross. The picture of
  the raised arm is taken of a later blow than the first one, and only while the game time is before its landing.
  The game was not changed. A fresh reviewer who only read gave "clean" for the two commits (`083108d5`,
  `eb509671`); both pictures were looked at: a raised arm, and a zombie on the ground with blood.
- **Follow-up:** The first review record of this step was written for `bce90ac4` before a second reader had seen the
  commits of the repair agent. Its window results are not counted: every window case ran again on `eb509671`, the
  commit that the reviewer read.

## U-30: The camera of a dead player is still, and the picture shows the kick of the killing blow
- **Step:** 12
- **Kind:** problem
- **Question or problem:** `survivors.lan.succession` failed at "death camera remains fixed while a teammate
  travels". The stored draws show why. The first draw with the body (559) stands at its place. The next one stands
  1.24 px beside it, the one after it 0.14 px, and all 856 later draws stand at the place again. The camera of the
  dead player has the same value in every draw. This is the kick of the blow that killed the survivor: section
  17.15 moves the picture by at most 5 px of the screen (2 px of the world) for 0.15 seconds after a hit on the
  player's own survivor, and says that it changes no place in the game. The drawn blow touches the body 50 ms after
  the host counted the hit, so the kick starts after the body shows. The check was written before the kick existed
  and asked for the same picture in every draw.
- **Options:** (a) give no kick to a player whose survivor dies; (b) hide the kick from the record of the draws;
  (c) teach the check the kick.
- **Chosen:** (c). (a) changes the game against its specification, and the blow that kills is the hit that a player
  should feel most; (b) makes the record tell less than the screen shows. A first form of (c) allowed any picture
  near its place for 0.15 seconds. A fresh reviewer refused it: it failed a right game whose kick starts after the
  first draw, it measured with the wrong clock, and it let a slide or a kick to the wrong side pass. The check now
  uses the law of the game's kick. The camera keeps its value in every draw. Only the hold after the killing blow
  may show a kick. Every draw has to stand where one kick puts it, within 0.005 px: at its place before the start,
  `size × (1 − age / 0.15 s)²` beside it after the start, and at its place again after 0.15 seconds. The size is
  2 px of the world at most, the picture goes away from the one who struck, and the kick starts after the last
  frame whose game time is before the touch of the drawn blow, at most 50 ms after it. After the kick at least two
  distinct draws show the same picture. The two other holds of the case, which no blow begins, may show no kick, as
  before. The reviewer also saw that no hold compared the picture at rest with the camera, so every hold now asks
  that it stands where the camera is. The size and the length come from `blood.cameraKick` of the content.
  Twenty-five new self-tests hold the limits. 32 deliberate changes of the check were tried (a limit removed, a
  wrong side, a wrong unit, a number that is one off), and each makes at least one self-test fail. The stored draws
  pass the new check from the draw with the body and from each of the next two, and fail it without the blow or
  with the blow from the other side.
- **Follow-up:** none. The check copies three numbers of the code: 50 ms from the start of a drawn blow to its
  touch (`SoundHands.LeadMilliseconds`), 50 ms for a long frame (`CameraKick.FrameMilliseconds`) and the zoom of
  the world (2.5). A self-test compares them with the code, so a change there fails it.

## U-31: One timeout of the LAN browser case in the window run
- **Step:** 12
- **Kind:** problem
- **Question or problem:** `lan-checks.rendered.browser` ended once with `DRIVER_ACK_TIMEOUT` as the second of ten
  cases of its group. It stopped while the input helper typed the long name of a camp, about 460 characters, into
  the menu of the host: the helper did not answer within 8 seconds. No session was hosted or found at that moment.
  This task does touch what the case uses later: the tag of the search for sessions is `KZ10?` now, and the menu
  has the new entry "Picture".
- **Options:** (a) look for a cause in the code; (b) run the case again alone.
- **Chosen:** (b). It passed alone on the same commit, and the nine other cases of the group had passed. The
  timeout did not come again, so its cause is not known; the place where it stopped points to a slow PC and not to
  the search for sessions.
- **Follow-up:** The case runs again with the last window group of this task; the summary has the result.

## U-32: The entries U-29 to U-31 were corrected in their place
- **Step:** 12
- **Kind:** problem
- **Question or problem:** An entry of this record is not rewritten later. U-29, U-30 and U-31 were written with
  commit `4eb71c29` and changed in the three commits after it, before the branch was pushed. The reviewer of
  these commits found errors of fact in them: the title of U-29 counted two faults where its text names three;
  U-30 named the wrong draw as the first one beside its place and described a check that the review then refused;
  U-31 said that the task does not touch what the browser case uses, and that the case was the last of its group.
- **Options:** (a) leave the wrong sentences and add entries that correct them; (b) correct the entries in their
  place and say so here.
- **Chosen:** (b). No choice of the three entries changed: the scenario was repaired and not the game (U-29), the
  check was taught the kick (U-30), and the case ran again alone (U-31). Only facts and the description of the
  check changed, in the same step and before anybody could read them on the pull request. A wrong sentence that
  stays beside its correction would mislead a reader of the record. The first wording is in `4eb71c29`.
- **Follow-up:** none.
