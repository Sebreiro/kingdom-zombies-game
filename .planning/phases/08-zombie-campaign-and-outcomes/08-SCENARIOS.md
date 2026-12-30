# Phase 8 saved scenarios

The [specification](08-SPEC.md) defines what the campaign does. These scenarios show it in the running game. Every fact with an exact limit is proven by a pure test; a scenario shows that the finished game follows the same rule. The [outline](08-PLAN-OUTLINE.md) says which plan adds which row.

Run a group with the shared checker, for example `node src/godot-game/tools/game-tests/check.cjs --group campaign.headless`. No row of a headless group opens a window.

## Shared terms

| Term | Meaning |
| --- | --- |
| Host time | `survivors.Brief.Elapsed` in ms, which every frame record has. `fixture-step` moves it. Real time also moves it a little |
| Complete record | A frame record with `survivors.World`. Up to 64 living and dead people and zombies every record is complete. Above that only one record per 100 ms is, and the others hold `Brief`. Cues, notices, HUD, own views and the `campaign` block are in every record |
| Near step | At most 1,000 ms, and 300 ms in a melee approach. Used while an event is awaited and within 5,000 ms of an edge |
| Far step | At most 180,000 ms, only when nothing is awaited |
| Clock `full` | The default day of 600 s and night of 300 s. The row crosses at least one boundary because a check asks for it |
| Clock `short` | The same clock, but the row stays inside the first daylight. No fixture changes the length of a day, so no row can hide a clock fault |
| Audit row | One line of `campaign-audit.ndjson` in the folder of the solo or host process. A row is written only when something changed, so the newest row can be older than the host time. "No wave" means: the host time went on and no row shows a new one |
| Exact edge | A pair such as 29,999 and 30,000 ms. Real time also runs, so a live row cannot hit it. A pure test proves it, and the row shows one value clearly below and one at or above |

## Setups and actions for tests

They exist only in a debug build and only in the owned folder of a test run.

| Name | What it gives |
| --- | --- |
| Mode `camp` | The authored camp with nothing built and two passive stand-ins outside the left border |
| Mode `camp-siege` | Wall 1 on both sides, one left tower, six armed warriors, 7,000 money and weapons for 20 more warriors. No stand-in |
| Mode `camp-last-portal` | As `camp`, but only `right.portal.1` lives |
| Action `fixture-step` | Moves the run by up to 180,000 ms |
| Action `fixture-portal-attack` | One hit of the host's survivor on a living portal, with a damage above 0 and at most 10,000. The normal rules do the rest. The answer, also a refusal, is `runAction.status` of the frame record. A guest can send it too, and the host answers `AccessLost` |
| Action `campaign-continue` | Closes the victory card like its button |
| Action `click-control` | Presses or releases the left mouse button in the middle of a named control. The buttons of the victory card take only the mouse, and a game without a window writes no places |

The secret of a run is the text from which all its draws come. The host of an ordinary run draws a new one. In a test mode it is the name of the mode, so every run of one mode gets the same waves. The campaign keeps only a hash of it, and the waves come from this hash.

## Rules for every row

- **Reset.** Only `resetRun` leaves a run. It takes the button on the defeat screen, closes an open map first, and leaves everything else through the in-run menu. It also closes a page that is open over the start menu. It fails with the name of the surface it could not leave. Between two rows the reset gives the shipped buttons back when the row changed them, also after a row that failed. The last row of a group ends the same way, because `close` uses it too.
- **Wait.** Every wait has a limit and says what it waited for. No row waits for a guessed time. A row that finds itself outside its calculated times fails with `CAMPAIGN_TIME`.
- **Walk.** A row walks only with `walk`. It puts the pointer on the side of the travel first, because a survivor who looks back walks slower.
- **Lost run.** If the camp falls although the row does not want it, the row fails with `CAMPAIGN_RUN_ENDED`, the causes and the host time.
- **Judges.** Each rule is judged by a function of its own. It refuses an empty list, a missing record and a missing field. A self-test shows one good sample and a bad one for each kind of fault, and another one proves that no judge is without a sample. A rule that found no case to judge fails too. Expected values come from the content files and from this page, never from the audit that is judged.
- **What a record tells.** `campaign-records.cjs` lists every member of the public world, of the short facts and of the campaign block. The rules for hidden places, hidden facts, silence and equal peers all read a record through it. They take the whole record and leave out only what the file names with its reason. A new member fails these rules until somebody decides about it there.
- **Evidence.** Each row writes its own record with the judged facts and its steps, also those of its earlier runs. The frame records, the audit file, the output and the end record of the process stay beside it.

## Values for the times

| Value | Number |
| --- | --- |
| Zombie speed in u/s | bloater and brute 1.0, spitter 1.2, armored 1.3, archer 1.4, shambler 1.5, runner 2.7 |
| Survivor | walks 3 u/s, sprints 5 u/s, 100 health |
| From the spawn point of portal 1, 2 or 3 to the outer face of wall 1 | 74, 164 or 254 u; to the main building 102, 192 or 282 u |
| Release | Defense: ready 2,000 ms after the hit, window 10,000. Retaliation: ready at once, window 60,000. Regular: window 90,000. Spawn i of n comes at start + i × window / n. The source is free at the end of the window |

## Headless group `campaign.headless`

One solo process runs the rows in their order. Every row starts a fresh run from the ordinary menu. The driver is `src/godot-game/tests/scenarios/campaign-headless.cjs`.

| ID and order | Mode and clock | Checks | Actions | Expected result |
| --- | --- | --- | --- | --- |
| `campaign.headless.nights`, 1 | `camp-siege`, `full`, ends at about 2,715,000 | AC-06, AC-07, AC-19, AC-20, AC-56 | 16 warriors, the ten new ones without bows, and one gatherer. Three nights and three dawns pass. 70 s before night 2 hit `left.portal.2` and `right.portal.2` with 1 damage. Hit `left.portal.1` with 1 damage 6 s before the dawn of day 4 | Night 1 has no Regular wave. Nights 2 and 3 have one of six zombies at `left.portal.1` and one at `right.portal.1`, and none elsewhere. The zombies of night 2 walk to the camp of both sides at no more than their speed, meet a warrior, and then one of them dies or harms a building. Each dawn has one Dawn event and brings wildlife. The gatherer has taken food before the dawn of day 2, and that dawn fills up every plant. HUD, sky and clock agree. The defense that waits over the dawn keeps stage 0, and the zombies that live over it keep their kind, health and items |
| `campaign.headless.sources`, 2 | `camp-siege`, `full`, ends at about 1,815,000 | AC-21, AC-22, AC-27, AC-29, AC-56 | 16 warriors. Destroy `left.portal.1` 100 s before the night of day 2 and `left.portal.2` 20 s after nightfall. Hit `right.portal.1` with 1 damage 40 s after nightfall and 5 s before the dawn | The night uses `left.portal.2` and `right.portal.1` only. The rest of the destroyed source never comes, its living zombies keep their items, and no other source replaces it. At `right.portal.1` the defense starts before the retaliation that was ready earlier, both after the regular release. The defense that is ready 3 s before the dawn goes on after it, and no other wave is open then |
| `campaign.headless.defenders`, 3 | Two runs of `camp`, `short`, each ends before 120,000 | AC-16, AC-19, AC-23, AC-24, AC-56 | First run: walk to +76 u, stay 5,000 ms, hit `right.portal.1` with 0 and with 10 damage. Walk home. Hit it again below and above 30 s after the first hit. Hit `left.portal.2` and `left.portal.3` with 1 damage. Second run: wait at 85 u, hit `right.portal.1` with 10 damage and walk between the six defenders. When they kill the player before more than three stand around him, put a helmet and plated armor on the next survivor and walk into their middle | Nearness and the refused hit call nobody. The hit with 10 damage calls six defenders of stage 0, ready after 2,000 ms. Before the first one no record has a new cue, notice, warning or danger music, or any other new value except the health of the portal. The hit below 30 s calls nobody, the later one calls wave 2. The farther portals call 10 defenders of stage 1 and 14 of stage 2 while `left.portal.1` lives. In the second run more than three zombies reach the player, exactly three strike him, and a fourth one waits beside them for a second |
| `campaign.headless.retaliation`, 4 | `camp-siege`, `short`, ends before 400,000 | AC-25 to AC-28, AC-56 | 16 warriors. Destroy `left.portal.1`, 10 s later `left.portal.2`. Watch 3,000 ms in steps of at most 100 ms when the first zombie comes within 38 u of the player, on either side. When archers kill it before a step of it was heard, follow the next one, until a step was heard or T0 + 100,000. Hit `right.portal.1` with 1 damage. Send the lethal hit on `left.portal.1` again | Each destruction commits one wave at the nearest living portal of each side, ready at once. Nobody knows the portal before its fall, and for 10,000 ms no record has anything new for the player. No record of the run shows a place on unknown ground. A zombie without a figure is heard walking, also when no audit row shows it there. None comes 3 u nearer in small steps without a step of its own, also when another one is heard. Every carcass is drawn in front of the stains. The rest of the destroyed source is cancelled. At `right.portal.1` the defense starts before the retaliation that was ready earlier, both after the running release. The repeated hit is refused and changes nothing. The second release has the same times as the first one, although many zombies live. Zombies that lived before are still there with their items |
| `campaign.headless.archetypes`, 5 | `camp-siege`, `short`, ends before 590,000 | AC-09, AC-10, AC-15, AC-16, AC-56 | 24 warriors, twelve on each side, and six more survivors without a job. Order main tier 3, `left.clearing.1`, `left.tower.2` up to tier 2 and wall 1 of both sides up to tier 3. Hit `left.portal.3` and `right.portal.3` with 1 damage. As long as one of the seven kinds is missing, hit one of them again in turn, at most six times, 30,500 ms apart, the last time before 280,000 and only with at most 60 living zombies. Hit `left.portal.1` 118 s after the first hit, and again until two zombies strike one structure at once, at most six times. Wait between both fights, out of reach of every bow and as near to the main building as that allows. Walk through the stain of a bloater when the way is free. When no living zombie has moved for 15 s, shoot the nearest one with the bow from 22 u. A zombie that shoots and has not moved for 15 s is shot also while others walk far away | All seven kinds come with the health and, within 2 percent, the speed of their table. At most six zombies strike one structure at once and at most three one survivor, and at least once two strike one structure. While a living zombie attacks a side of the camp on explored ground, no warrior of this side walks to loot (U-67). A spit ends at most once and has one victim, a survivor, a defense or the ground, and at least one hits a defense or a survivor. A burst and its stain take no health, no speed and no condition from anybody: what somebody within 3 u loses is explained by hits, as for everybody else. The drawn spits, splashes, bursts and stains fit the public rows, and a stain lasts 20,000 ms. A missing kind fails with `CAMPAIGN_ARCHETYPE_MISSING` |
| `campaign.headless.belongings`, 6 | `camp-siege`, `short`, ends before 590,000 | AC-11, AC-13, AC-14, AC-56 | 16 warriors. Read the whole stash. Hit `right.portal.1` and `right.portal.3` with 1 damage. As long as no archer that has shot was judged, hit `right.portal.3` again, at most five times, 30,500 ms apart, the last time before 330,000. Wait behind the warriors, walk to each corpse in reach before a helper takes anything, select it and open its containers. Read the stash again at the end | Every zombie has money, trousers and the promise of its type from its first row on. A corpse has the same items with the same IDs and counts, and none is new, repaired or filled up. A weapon lost at most one point of condition since the last look, armor no more than the last blows can take, and everything else nothing. Each shot of an archer costs one arrow, whatever it aimed at, and the total never rises. No zombie ever holds an item of the stash or gets one. What is new in the stash was on a zombie or a person, and what left it is with a person. Only food and arrows can be used up. At least three corpses are judged, one of them of an archer that has shot. Fewer fail with `CAMPAIGN_CORPSES`, no archer with `CAMPAIGN_NO_ARCHER` |
| `campaign.headless.retreat`, 7 | Two runs, `full`: `camp-siege`, ends at about 990,000, and `camp-portal`, ends at about 1,801,000 | AC-30 to AC-32, AC-56 | First run: from D − 60,000 on destroy the three left portals, each one when two zombies of its successor live. Destroy `right.portal.1` after the first exit, while a zombie is still more than 40 u away from it. Second run: order main tier 3, `left.clearing.1`, `left.clearing.2`, `left.wall.3` up to tier 2, `left.wall.2` up to tier 3, `right.wall.1` and `right.tower.1`. Destroy `left.portal.2` at D − 85,000. Shoot the first zombie of the line with the bow as long as it cannot hold until dusk. When it is alone, destroy `left.portal.3`. Go outside behind it, wait for the dusk, lead it away to -315 u, walk past it and go home | Before D every zombie attacks. In the first row after it every older one retreats to the nearest living portal of its side, or of the other side if its own has none. A new destruction gives a new destination. No zombie jumps. Who arrives is gone, without a body, a corpse or an item, and its ID never comes back. Who came after the dawn attacks. The kept zombie attacks in the first row after dusk with the same ID, health and items, and goes home again after the next dawn. Night 2 comes only from the right |
| `campaign.headless.barriers`, 8 | Two runs, `short`, each ends before 590,000: `camp-last-portal` and `camp-siege` | AC-02 to AC-05, AC-56 | First run: walk to the open edge and to the last living portal. Hold the key against it, jump, sprint and send one step of 60,000 ms. Destroy it with the key still down. Second run: 16 warriors and two more survivors without a job. Hold the key against `left.portal.1`, jump and sprint, and ask for `left.clearing.2` there. Destroy `left.portal.1`, wait until no zombie lives, walk past the ruin to `left.wall.3`, order `left.clearing.2`, and hit the destroyed portal again | Every site, portal and plant stands at the place of the content files. The edges are at 320,000 subunits on both sides. The survivor stands at the face of a living portal, jumps there and sprints against it, in the first run on the right side and in the second one on the left side. No record shows him beyond the face. After its fall the same key carries him on. The request at the barrier is `OutOfReach`. `left.wall.3` and `left.tower.3` say `TreesBlock` before the clearing and are accepted after it. The plants stay, and no new kind of item appears. The second hit is `InvalidAction` and changes nothing |
| `campaign.headless.assault`, 9 | Two runs: `camp-siege`, `full`, ends before 760,000, and `camp`, `short`, ends before 400,000 | AC-35 to AC-40, AC-56 | First run: buy warriors until seven are ready on the left side. Ask for a squad at the left rally before `left.portal.1` is known, and again after a walk to -76.5 u. Buy the eighth warrior. Ask without carried money, from the right rally, with the price 24, and for the unknown `left.portal.2`. Hit `left.portal.1` once with 1 damage at 585,000. Send the squad with the key E at 590,000 and ask again at once. Second run: a new camp has places for six people only, and the squad needs 16 warriors. So let three Workers raise the main building to level 2 and build the barracks while the player explores, take their job away from two of them, and recruit up to 18 people. Let the stand-in shoot the barracks down, because it would stop the next arrow. Wound one survivor with an arrow. Make four archers and eleven melee warriors, and give the wounded one the job of an archer. Send the right side and recall it. Hit `right.portal.1` with 1 damage. Build `right.tower.1` and `left.wall.1`, shoot the wall down with twelve arrows and order the rebuild in the same moment | First run: the rally is 5 u inside the wall on both sides. The answers are `NoTarget`, `NotEnoughReady`, `InsufficientMoney` although the stash has more than 500, `OutOfReach`, `StaleQuote` for the price and for the target, one `Accepted` and `SquadOut`. Only the accepted one costs money: 25 of the player, nothing from the stash. Eight warriors go, four of each role, and nobody else. The nightfall does not call them back. They hit a zombie before the portal, destroy it with their own hands, turn back and attack no other portal. Nobody replaces a dead member. After each mark of 20 s the sides differ by at most one warrior. Second run: the squad has seven healthy, armed warriors and the wounded one with bare fists, and costs 25 once. A melee guard answers the first zombie at 15 u, an archer at 16 u, and the archer does not walk to it. With the wall, border, post and rally are at 25, 22 and 20 u on the side of the wall, and each post that stands long enough has a guard. In the record of its fall they are at 12, 9 and 9 u, and after the rebuild at 25, 22 and 20 u again. The side keeps its warriors and everybody walks. The tower alone moves nothing |
| `campaign.headless.returns`, 10 | `camp-siege`, `short`, ends before 590,000 | AC-41 to AC-43, AC-56 | 24 warriors, twelve on each side. Walk to -76.5 u and back. Send a squad and call it back at once. Send another one and call it back with the key E 13 s later. Ask for a second recall, and for a new squad when eight others are ready. When the squad is home, send a third one and destroy `left.portal.1` 15 s later. Leave the run with the open inventory | The second squad and the third one turn back once, for the recall and for the destroyed portal. All members walk home at 3 u/s at most and nobody passes the ruin. While they walk the side is `Returning`, shows their number, and answers `SquadReturning` to both requests. When the last one is inside the border, the side is free. The first order is over in the moment of its recall and never returns. Each send costs 25, and nothing is given back. No squad gets a new member |
| `campaign.headless.defeat`, 11 | Three runs, `short`, each ends before 300,000: `camp-siege` once and `camp` twice | AC-08, AC-44, AC-45, AC-56 | Living run: ask for a job, a recruit and a squad to the known `left.portal.1`. Then give Map the Enter key and Inventory the keypad Enter on the controls page of the start menu. First run: open the map twice, and close it with the keypad Enter on its button and with Enter. Stand behind the main building and let the bow stand-in shoot it down with 28 arrows. Before the second run give Map also the Tab key, in the place of M. Second run: let three Workers build the barracks and recruit up to eight people, because a new camp has six. Walk to the club stand-in and die by six blows of 18. Wait until Respawn is active, go to it with keys alone and press Enter. Repeat it until all eight are dead, each time in another way: Tab, one of the four arrows, Tab once round the card, and the arrows once round. After the first end send the same three requests, after the second one for a Respawn. After both press E, I, M and Escape, and after the second one also Tab. Leave both runs with Enter on the button of the defeat screen. At the end give the shipped buttons back | The living run accepts all three requests. The first run ends with `MainDestroyed` alone while eight people live, the second one with `NoSurvivors` alone while the main building has its 600 health. Each end is on day 1 and has one cue. In more than 20 records after the end nobody moves, no building and no money changes, and host time stands still. No audit row after the defeat has another health of a person or a zombie. The three requests get `AccessLost` and the Respawn `Defeated`, and no key opens a window, the map or the menu. The keypad Enter presses the button of the map, and Enter presses Respawn and the button of both defeat screens, although two actions have these keys (U-104). Enter as the key of Map also closes the map. Tab leads from the card of the dead player to Respawn, although Map has it. While somebody lives, the second run goes on |
| `campaign.headless.victory`, 12 | Two runs: `camp-last-portal`, `full`, ends before 1,100,000, and the same mode for a moment | AC-08, AC-46 to AC-48, AC-56 | First run: wait until 840,000, hit `right.portal.1` with 1 damage, wait for three zombies and destroy it. Walk, open the camp window and close it with one Escape. Continue twice. Go to -15 u and play over the dawn of day 2. Let zombies and stand-in arrows destroy the main building. Leave from the defeat screen. Second run: destroy the portal at once and leave from the open card | Five destroyed portals are no victory for 840,000 ms. The sixth one brings it on day 1 with one cue. A victory never comes after a defeat. The other three zombies of the wave never come, nobody retaliates, no notice names the destruction, and the living zombies keep their items. Host time runs on around the card. Continue closes it and changes nothing that the player owns. The second Continue is answered too and changes nothing. At the dawn all three zombies still attack, without a second cue. The defeat comes on day 2 and names the victory of day 1 |
| `campaign.headless.exploration`, 13 | `camp`, `short`, ends before 400,000 | AC-26, AC-50, AC-51, AC-56 | Buy one hunter job and stay in the camp until the hunter stands still at 20 u or farther. Walk to 75 u and to 77 u. Walk back to -10 u, die by the arrows of the bow stand-in and watch for 10,000 ms. Open and close the map with M, and take the next survivor with Down and Enter. Destroy the known `right.portal.1` and then the unknown `left.portal.3`, play 10,000 ms and open the map with M. Leave the run from the map | The explored ground ends 24 u behind the hunter, at 44 u or farther and more than 3 u farther than anybody else could explain. At 75 u no portal is known, at 77 u the row and the marker of `right.portal.1` are there. While the player is dead the ground follows only living survivors. The destroyed known portal is a ruin on the map. The unknown one falls when the ruin has come to rest, and for 10,000 ms no record has anything new. The known ground has no hole. In no record does a marker, the map or anything else in the public world stand outside the ground that was known in that moment, and no text names a zombie, a corpse or a pile that the player has not seen, and at the end zombies of the retaliation live out there |

**Steps.** A quiet day goes in far steps. While a zombie lives or a wave is open the steps are near ones, so the fights are those of a real run. In `nights` a step is at most 150 ms while a zombie is within 45 u of the main building, because a warrior meets and kills a zombie within one longer step.

**Crowd in `nights`.** A Regular wave of the first stage sends one zombie each 15 s. Two archers often kill it 5 u before a warrior reaches it, so with the Regular wave alone the arrival is a matter of chance. That is right for the game but proves no arrival. The defenders of the second portals give the archers more targets. Only the zombies of the Regular waves are judged.

**Outpost in `archetypes`.** The warriors meet nearly every zombie before it reaches a wall, so strikes at a structure would be a matter of chance. A tower does not move the post of the warriors, only a wall does. So `left.tower.2` stands alone at -71 u and the zombies strike it on their way. The shamblers of the far portal come to it one by one, and the tower kills most of them. The six defenders of `left.portal.1` come with them, so several arrive at once.

**Works in `archetypes`.** In daylight the idle warriors of a side that nobody attacks carry the belongings of the dead home, also from the other side of the camp. They turn back when a zombie comes to explored ground on their side (U-67), and until they are there nobody guards the wall. With small walls and a small main building the camp then falls in some runs. So both walls and the main building get tier 3 before the first hit.

**Standstill in `archetypes`.** A spitter hits a wall from 16 u, and a warrior goes only for a zombie within 12 u of him. So in some runs one spitter stands outside for minutes and spits at the wall. The player then ends the fight with his bow, as a real player would. He does not wait for zombies that still walk far away. Otherwise a spitter bars his way into the stain of the only bloater, and the stain lasts 20 s. The warriors meet a bloater about 37 u from the main building. So he waits near the main building: from 20 u on the other side the way through the stain takes longer than 20 s.

**Contact limits.** `defenders` proves the limit of three at one survivor. There one zombie must stand in reach of the player for a second without a strike of its own, while exactly three strike him. Without the limit it would strike, so the row then fails. `archetypes` does not prove the limit of six at one structure. At least two zombies must strike one structure there at once, and the row fails when a seventh one strikes it, but in most runs so many never come. The C# test `ZombieTargetTests.Slot_ManyTargetsTogether_KeepsEachLimit` proves the limit of six. A strike keeps its place until it ends, also when the zombie or the player walks away, and the row counts it as long. The strike rows of the public world name no target. The row takes every structure and survivor that the zombie can reach at that moment and looks for a way to share the strikes out within the limits. Only a fight without such a way is a violation.

**Spits.** Every impact of a spit needs a spit that flew. One at a target close by starts and ends within one step, so no record shows it in the air. Then the row takes the shot of the spitter as its flight, if time and distance fit the speed of a spit. An end is told by its spit, its time and its victim, so one spit that hits two people in one moment is found.

**Home at the dawn in `nights`.** A runner that came less than a second before the dawn of day 4 can be back in its portal before the next audit row. The row names it in `compared.home` and compares the others.

**Evidence kept.** Every row keeps the judged samples, the waves with `ReadyAt` and `StartedAt`, each spawn with the host time at which the audit first showed it, and the steps of host time of all its runs. The two silent LAN rows also keep how many milliseconds the picture of each player was behind.

**Silence.** A record is compared with the last one before the event. Every value that is new counts, except what changes all the time, such as the clock, the places of people and animals, and what a warrior does on his way to the stash. Each exception names only the members that its reason covers. A known cue or sound that comes again is new, because both are counted. The camp may work on, and danger music may start when a zombie is within 16 u or at the camp. No two records lie more than 700 ms apart. So these parts go in steps of at most 500 ms. A guest draws and hears a moment a little later than the host, and after fast steps many seconds later. So the LAN rows wait until each guest draws the present moment, and then let this part run in real time. After it the picture of each guest may be at most two seconds behind. No danger music may play before it. A player who knows a portal sees its health and its ruin, and one within 40 u may hear it fall, but he does not have to.

**Fixture in `assault`.** One hit of 1 damage calls the six defenders before the squad leaves, so the squad meets zombies on its way. No fixture hit comes after the send. A loss of portal health counts for the squad only when a living member and no other survivor could reach the portal in that moment or up to 1,000 ms before it, the longest flight of an arrow over 16 u. The same holds for the first zombie, which must also stand farther than 41 u from the camp, out of reach of the tower.

**Balance of the sides.** The camp shares its free warriors out at each mark. Who fights keeps his side, so a side may have more than one warrior more only when all of them fight. A mark is not judged when somebody died, was hired or came back between the two audit rows around it.

**The wounded fighter in `assault`.** The stash of `camp` has 240 arrows and 20 melee weapons. An archer takes 60 arrows and a melee warrior two weapons, so it arms four archers and ten others. The next warrior finds nothing and goes to the left side. The wounded one goes to the right side as its eighth warrior. A survivor who rested before he was hit goes on resting: the specification counts only the place, the zombies near him and what he does. So he heals from the first moment on, from 78 to 100 health in 11 s, and the squad must leave before 10,500 ms have passed. One arrow may meet a neighbour of its target. The wounded one is who lost the health.

**Post of the guards.** No public row names the post of a side. A guard names the wall that he guards, or none for the refuge. The row reads the post from that. The archers stop within 3 u of their post.

**Key E.** The squad of the first run of `assault` leaves with the key E at the rally. The squad of its second run and the second squad of `returns` are called back with it. The other orders use the action behind the key. The prompt takes no key for 1,000 ms after its offer changed, so the row waits until the same line has been shown for 1,100 ms.

## Headless LAN group `campaign.headless.lan`

A host and three guests are four processes with four profiles on one loopback port. The rows use them one after the other. The driver is `src/godot-game/tests/scenarios/campaign-headless-lan.cjs`. The group belongs to `campaign.headless`, so its command runs both.

| ID and order | Mode and clock | Checks | Actions | Expected result |
| --- | --- | --- | --- | --- |
| `campaign.headless.lan.start`, 1 | Two ordinary runs, then two `camp-siege` runs, `full`, each ends at about 1,595,000 | AC-01, AC-18, AC-20, AC-56 | An ordinary run with the host alone, and again with three guests. guest-1 holds Enter on the tab People while the host takes money out of the stash, and then lets go. The same two starts with `camp-siege`, each played with the same steps to 95 s after the second nightfall | Both ordinary runs have the same eight survivors, one kit, main tier 1, no other site and six undamaged portals. Four players control four of the eight. All four show day 1, stage 0 and daylight. The held tab opens once, after the key goes up. Both long runs have one secret, no regular wave in night 1 and two of six zombies in night 2, with the same stage, weights and quality |
| `campaign.headless.lan.waves`, 2 | `camp`, `short`, ends before 200,000 | AC-25, AC-26, AC-51, AC-56 | guest-1 walks to 76.5 u and back to the main building. The host destroys the unknown `left.portal.1` and plays 12,000 ms without steps. guest-1 sends a portal hit himself | `right.portal.1` is known to all four. One retaliation wave comes on each side, ready at once, and no record of a peer has anything new but zombies on known ground. The zombies of `right.portal.1` are on all four peers with the same IDs and places. Those of `left.portal.2` walk on unknown ground and are on no peer. The host answers `AccessLost` and no portal loses health |
| `campaign.headless.lan.orders`, 3 | `camp-siege`, `short`, ends before 590,000 | AC-38, AC-41, AC-43, AC-56 | Three guests join, and the last one who has a warrior leaves again. Below, guest-3 is this guest, and guest-1 and guest-2 are the other two. guest-1 explores the next portal on the side of this warrior. The host buys warriors until eight are ready there. guest-1 asks for a squad to the second portal of that side. guest-1 and guest-2 press E at the rally at the same moment. The host buys two more warriors. guest-3 joins while the squad is on its way out. The refused guest calls the squad back | The wrong target is `StaleQuote`, costs nothing and sends nobody. One send is `Accepted` and takes 25 from its sender. The other one is `SquadOut`, costs nothing, and its prompt says that no squad was sent. guest-3 gets the warrior it had, because the run remembers it. A new player would get any free survivor. The order keeps the other seven with their things, and nobody comes in his place. The recall is `Accepted` and free. Both guests at the rally read `Returning` with the same number |
| `campaign.headless.lan.outcomes`, 4 | `camp-last-portal`, `short`, ends before 590,000 | AC-46, AC-48, AC-49, AC-56 | The others come to the fire in short steps. All four players wait at -30 u. One hit, three zombies, then a lethal hit on the last portal. guest-1 sends `campaign-continue`. guest-3 clicks the main menu button of his card and confirms. The host continues, and guest-3 joins again. The stand-in destroys the main building. guest-3 leaves the defeat screen and joins by address | The card comes to all four together and names day 1. `campaignContinue.closed` of guest-1 is false and all cards stay. guest-3 is asked first with the focus on Stay, and only he leaves. The other cards close together, zombies and players keep their state, and guest-3 comes back without a card. The defeat comes to all four together, with one cause and the earlier victory. Each end sounds once. The host refuses the last join, and `error` of guest-3 starts with `Ended` |
| `campaign.headless.lan.exploration`, 5 | `camp`, `short`, ends before 300,000 | AC-50, AC-51, AC-56 | guest-1 walks past 77 u and guest-2 past -77 u, and both walk back. The stand-in shoots guest-3 west of the main building. guest-3 watches each of the others for 4 s. He opens the in-run menu with the focus on the row of guest-1, guest-2 dies with an open inventory, and he closes the menu. He opens it again, guest-2 takes a new survivor, guest-1 dies with an open map, and he closes it. He goes to the row of guest-2 with the arrows, and guest-2 dies with an open menu. guest-3 and guest-1 respawn. After the first `focus` request all of this uses keys only. The host destroys the unknown `right.portal.3` and plays 10,000 ms without steps | All four show the same ground from about -101 u to 101 u and both first portals, also after the way back. The death and the watching add nothing. The card of each dead player always has the focus: Enter follows guest-1 from his kept row, and it follows the host from Next teammate after each lost row and each death. No Enter takes a survivor before the arrows lead to Respawn. The fall gives no peer anything new for 10,000 ms, and the zombies that it calls are on no peer before they come to known ground |

**Rules for every LAN row.**

- **Host time.** Only the host moves it. A guest who walks waits until his own record shows the new time.
- **Comparison.** All peers are compared at one state, which is a host time with its revision, that each of them has a complete record of. Every member of the public world, the known ground and the fixed marks of the map must be the same. The failure names the first member that differs, the peer and the time. A comparison needs at most 64 living and dead people and zombies, or it fails with `CAMPAIGN_CONVERGE_BODIES`.
- **The secret of a run.** The audit of the host has the hash of the secret, as its member `Secret`. The live search looks for this hash in every record of a guest. The text behind the hash is not in the audit, so the live search cannot look for it. `CampaignWireTests` looks for that text in every byte that a guest gets.
- **Hidden facts.** At the end of a row every record of every guest is searched, complete or short, from the first record of the row on. The names of the hidden facts are all member names in the audit of the host. No member of a record may have one of them, except the few of the player's own things that `campaign-records.cjs` names. No text of the record has the hash of the secret or the ID of a wave. The failure is `CAMPAIGN_LEAK` with the peer and the place of the member.
- **Places.** The rule for hidden places runs on the records of every peer, with the portals of the host's audit as reference. It judges everything in the public world that has a place: zombies, bodies, corpses, loot, arrows, spits, impacts, portals and people. The own buildings, the plants and the animals are public everywhere. A public row gives the place of a zombie in steps of 10 subunits, so a zombie within half a step of the border counts as inside. The walls of `camp-siege` stand on ground that nobody has seen, so its marks of the own camp are not judged.
- **Together.** A card or a screen comes to a guest at the time of the host or with the next world that he gets. He never shows it before the host does, and it does not go back.
- **Race.** Both players press E after their prompt has stood still for 1,100 ms. If the first squad left before the second press, the game sends nothing for it. Then the first player calls his squad back and both begin again, at most three times.
- **Audit.** Only the host writes `campaign-audit.ndjson`.
- **End.** The guests leave first, the last one before the others, then the host.

### Times

**`campaign.headless.nights`.** The dawn of day 4 is D = 2,700,000.

| What | Host time |
| --- | --- |
| Night 1 | 600,000. The look at the HUD and the sky is at 601,000 |
| Dawn of day 2 | 900,000. The row waits until 910,500 for a second Dawn event |
| Hits on the second portals | 1,430,000 to 1,433,000. Their ten defenders each come to the camp together with the first zombies of night 2 |
| Night 2 | 1,500,000. The last spawn is at 1,575,000, the source is free at 1,590,000, and the judges run at 1,592,000 |
| Arrival in night 2 | A runner needs about 27 s and a shambler about 50 s to the wall. The warriors go out to meet them about 10 u before it |
| Night 3 | 2,400,000, judged at 2,492,000 |
| Hit before the dawn | D − 6,000, at most 300 ms earlier or later |
| Six spawns | D − 4,000 to D + 4,333, three on each side of the dawn |
| Last check | D + 15,000 |

**`campaign.headless.sources`.** N = 1,500,000 is the nightfall of day 2.

| What | Host time |
| --- | --- |
| First destruction | N − 100,000 to N − 95,000. Its two releases end about N − 40,000 |
| Second destruction | N + 20,000 to N + 25,000, after two of six spawns |
| Hit on the busy `right.portal.1` | N + 40,000 to N + 45,000. Its defense is ready 2,000 ms later |
| Free moments of `right.portal.1` | N + 90,000 for the defense, N + 100,000 for the retaliation |
| Hit before the dawn | N + 295,000 to N + 296,000. The six spawns come from N + 297,000 to about N + 305,500 |
| Last check | N + 315,000 |

**`campaign.headless.defenders`.** T is the hit with 10 damage. This mode has no warriors, so the first run ends before the zombies are at the camp. In the second run the hit is at about 41,000, all six defenders are outside 10,333 ms later, and the crowd stands around the player a few seconds after that. With a bow and blades the six kill him before that. They have gathered at his body then, and the next survivor meets them about 20 s later.

| What | Host time |
| --- | --- |
| Hit T | About 35,000: 28 s of walking, 5 s of waiting |
| Six spawns | T + 2,000 to T + 10,333. The survivor walks away in front of them. A runner is slower than he is |
| Hit within the cooldown | T + 20,000 to T + 28,000 |
| Hit after the cooldown | T + 30,500 to T + 33,000 |
| Hits on the farther left portals | Up to T + 36,000 |
| Last check | Before T + 40,000, when the first runner can be at the main building |

**`campaign.headless.retaliation`.** T0 is the first destruction.

| What | Host time |
| --- | --- |
| Second destruction T1 | T0 + 10,000 to T0 + 15,000, in the middle of the release at `left.portal.2` |
| Hit on `right.portal.1` | T0 + 20,000 to T0 + 40,000. Its defense is ready later than the waiting retaliation of T1 |
| Free moments of `right.portal.1` | T0 + 60,000 for the defense, T0 + 70,000 for the retaliation |
| Last check | T0 + 130,500, after the last spawn at T0 + 120,000 |

The next real news for the player after the silent part comes from the camp: a warrior takes something out of the open stash. In the measured run the silent part ended at 18,293 ms and this came at 20,277 ms. T0 can come at most one step of 1,000 ms later, so a reserve of about 1 s stays. Whoever makes the way to T0 or the silent part longer must measure this again.

**`campaign.headless.archetypes`.** T is the first hit, at about 234,000, after the works.

| What | Host time |
| --- | --- |
| Way of 254 u to the wall | Bloater and brute 254 s, spitter 212 s, armored 195 s, archer 181 s, shambler 169 s, runner 94 s |
| Shamblers of `left.portal.3` at the tower | T + 140,000 |
| First hit on `left.portal.1` | T + 118,000. Its zombies need 20 s to the tower |
| Last further hit there | Before 480,000 |
| Death of the bloater | At about T + 272,000, and 20 s for its stain |
| End | At about 527,000, always before 590,000 |

**`campaign.headless.belongings`.** The player waits at least 26 u from everybody who shoots. Zombie archers hit a wall from 14 u, where no warrior answers, and after its fall their arrows would meet him. T is the first hit, at about 9,000. The clock starts at 0 in daylight, and helpers haul only in daylight.

| What | Host time |
| --- | --- |
| Six zombies of `right.portal.1` | At the warriors from T + 30,000 on, dead at about T + 50,000. The first corpses are judged then |
| Fourteen zombies of `right.portal.3` | A runner needs 94 s, an archer 180 s, a bloater or a brute 254 s to the wall |
| Corpse of an archer | At about T + 225,000, when no living zombie is within 14 u of the way |
| Last further hit | Before 330,000, so its archer arrives before 520,000 |
| End | Before 590,000 |

**`campaign.headless.retreat`, first run.** D = 900,000 is the dawn of day 2.

| What | Host time |
| --- | --- |
| Destruction of the three left portals | From D − 60,000 on, each about 11 s after the one before. All three before D − 5,000 |
| First exit | At about D + 8,000 through `right.portal.1`, by the youngest zombie of the right side |
| Destruction of `right.portal.1` | Right after the first exit. The others then go to `right.portal.2` and leave there from about D + 77,000 on |
| End | D + 90,000 |

The zombies of the left side go through the camp to the right side. The warriors kill some of them on the way, and that is right.

**`campaign.headless.retreat`, second run.** The dusk of day 2 is at 1,500,000 and the next dawn at 1,800,000. The first zombie of the wave is a runner. It cannot hold until dusk, so the row shoots it with four arrows. The kept zombie is the next one, `zombie-000003`, a shambler without a weapon. The calculated times are those of the plan.

| What | Calculated | Measured |
| --- | --- | --- |
| All works complete | Before 590,000 | 336,000 |
| Destruction of `left.portal.2` | D − 85,000 | D − 85,000 |
| The kept zombie is alone, destruction of `left.portal.3` | D + 76,000 | D + 64,000 |
| At `left.wall.3` | D + 152,000 | D + 136,000 |
| `left.wall.3` is broken | D + 287,000 | D + 278,000 |
| At `left.wall.2` | D + 340,000 | D + 330,000 |
| Health of `left.wall.2` at dusk | 460 of 2,200 | 688 |
| Farthest place of the way out | -315,000 | -307,000 at 1,656,000 |
| At the next dawn | At the wall | On the way back, at about -100,000 |

The audit writes a row only when a fact changes. A zombie that strikes a wall changes no fact of it, so the last row before dusk can be some seconds old.

**`campaign.headless.barriers`.** T0 is the destruction of `left.portal.1` in the second run.

| What | Host time |
| --- | --- |
| First run: destruction of `right.portal.1` | At about 306,000 |
| First run: at the other edge | At about 382,000 |
| Second run: T0 | At about 39,000, before 140,000 |
| No zombie lives and no wave is open | At about T0 + 162,000, before T0 + 240,000 |
| Order of the clearing | At about 263,000 |
| Clearing done | At about 324,000, before 580,000 |
| End | At about 395,000 |

**`campaign.headless.assault`, first run.** The nightfall is at 600,000.

| What | Host time |
| --- | --- |
| Seven warriors ready on the left side | At about 8,000 |
| Eight ready | At about 66,000, after the walk to the portal and back |
| Hit with 1 damage | 585,000, at most 500 ms earlier or later. The six defenders come from 587,000 to 595,333 |
| Send | 590,000, at most 1,000 ms earlier or later |
| First zombie hit by the squad | At about 602,000, about 71 u from the camp |
| First hit on the portal | At about 615,000 |
| Portal destroyed | At about 635,000, always before 720,000 |
| Squad at home | At about 655,000, always before 760,000 |

**`campaign.headless.assault`, second run.** H is the arrow that wounds the survivor.

| What | Host time |
| --- | --- |
| All seven at the fire | At about 53,000, after the walk to +76.5 u |
| H | At about 55,000 |
| Send | At about H + 3,600, always before H + 10,500 |
| Recall with the key E | About 4,200 ms after the send. Then the members are outside the border of 12 u |
| Hit on `right.portal.1` | At about 67,500 |
| First answer of a guard | At about 101,000 |
| Tower complete | At about 150,000 |
| Wall complete | At about 182,000 |
| Wall destroyed and rebuild ordered | At about 214,000 |
| Rebuild complete | At about 227,000 |
| End | At about 230,000 |

**`campaign.headless.returns`.**

| What | Host time |
| --- | --- |
| First send and recall | At about 54,500, within 500 ms, before anybody was outside the border |
| Second send S | At about 64,500, so that the next mark of 20 s falls into the way home |
| Recall | S + 13,000 to S + 15,000, when all members are outside the border |
| Eight others ready | At the next mark, about 1,500 ms after the recall |
| Second squad at home | At about S + 28,000 |
| Third send | Right after that |
| Destruction of `left.portal.1` | 15,000 ms after the third send, always before 20,000 ms |
| Third squad at home | About 15,000 ms later |

**`campaign.headless.defeat`.** One arrow takes 22 of the 600 health of the main building, so 28 arrows are needed. The stand-in has 30. An arrow is low only in the first 1 u and in the last 2 u of its way. People at the fire stop about 4 u from the building, so they do not stand in the way. They walk there in steps of 250 ms, because one step of 1,000 ms would carry them 3 u further.

| What | Host time |
| --- | --- |
| Main building destroyed, first run | At about 74,000 |
| One life in the second run | About 12,600 ms: the way, six blows and the respawn delay |
| Last death | At about 99,000 |

**`campaign.headless.victory`.**

| What | Host time |
| --- | --- |
| Hit with 1 damage | 840,000 |
| Release begins | 2,000 ms later, six zombies in 10,000 ms |
| Lethal hit | With three living zombies, at about 846,000 |
| Dawn of day 2 | 900,000 |
| First zombie at the main building | At about 900,500 |
| Defeat | At about 915,000, with about eight stand-in arrows |

**`campaign.headless.exploration`.**

| What | Host time |
| --- | --- |
| Hunter stands before an animal | At about 15,500, at about 28 u |
| Player at 77 u | At about 43,000 |
| Death of the player | At about 81,000, after six arrows |
| Known portal destroyed | At about 91,000 |
| Unknown portal destroyed | About 2,300 ms later |
| End | At about 104,000 |

The spectator view of a solo player stays where he died, because it follows only other players. All texts of a record are searched for the names and IDs of the portals, not a chosen part of them.

**The four ways out.** `resetRun` meets every surface once in a running game: the open inventory at the end of `returns`, the defeat screen at the end of `defeat` and of the first run of `victory`, the victory card at the end of the second run of `victory`, and the map at the end of `exploration`. Each row first checks that this surface is shown, and then that the main menu is there.

**`campaign.headless.lan.start`.** The long runs end 95,000 ms after the nightfall of day 2 at 1,500,000. The last zombie of that night starts at 1,575,000 at the latest.

**`campaign.headless.lan.orders`.** The way of the squad to the portal takes about 26,000 ms. guest-3 waits with a running game in the menu after he has left, so he is in the run about 2,000 ms after the send. If the squad is not on its way out any more, the row fails with `CAMPAIGN_TIME`.

**`campaign.headless.lan.outcomes`.** An arrow needs about 1,700 ms from the stand-in to the main building. The run can end just before an arrow; the refusal of that arrow is no failure when the audit has the defeat. The people come to the fire in steps of 250 ms, because a longer step carries them into the way of the arrows. At -30 u no zombie beside the main building turns to a player, and the arrows pass high over him.

**`campaign.headless.lan.exploration`.** The steps for the focus come before the fall of the far portal. Its zombies reach the camp about 60,000 ms later, so they would kill players in these steps.

**`campaign.headless.lan.waves`.** The mode has no warriors, so the row ends before 35,000 ms after the destruction. The fastest zombie, a runner of `right.portal.1`, hits a player at the main building 37,800 ms after it (measured). The host goes on while the records of four players are judged, so a slow judge can break this row. So guest-1 goes home first.

### Measured seconds

Real time of one row on the development machine, without the start of the process. An allowance is at least 1.4 times the slowest pass, rounded up to 10 s, and never below 60 s. The driver checks its limits against this table. Most of the seconds are from a machine that did nothing else, the newer ones from one with other work beside them. Beside ten busy threads on 16 logical processors all LAN rows pass too, and `start` takes 133 s. The number of `campaign.headless.lan.exploration` has two measured parts: the slowest pass before the steps for the focus of the spectator card, 81.7 s, and these steps, 10.5 s. The passes with the steps took 78.4 s. The numbers of `nights`, `belongings`, `retreat`, `barriers`, `assault`, `returns` and `defeat` are from 2026-12-26 with the camp buildings of quick task 261223-m4l, which make the camp of these rows bigger. The window rows ran beside them.

| Row | Slowest measured pass | Allowance |
| --- | --- | --- |
| `campaign.headless.nights` | 136.1 s | 200 s |
| `campaign.headless.sources` | 86.6 s | 130 s |
| `campaign.headless.defenders` | 46.7 s | 70 s |
| `campaign.headless.retaliation` | 41.0 s | 60 s |
| `campaign.headless.archetypes` | 224.8 s | 320 s |
| `campaign.headless.belongings` | 188.7 s | 270 s |
| `campaign.headless.retreat` | 299.2 s | 420 s |
| `campaign.headless.barriers` | 86.6 s | 130 s |
| `campaign.headless.assault` | 106.2 s | 150 s |
| `campaign.headless.returns` | 56.0 s | 80 s |
| `campaign.headless.defeat` | 54.1 s | 80 s |
| `campaign.headless.victory` | 39.7 s | 60 s |
| `campaign.headless.exploration` | 19.3 s | 60 s |
| `campaign.headless.lan.start` | 108.7 s | 160 s |
| `campaign.headless.lan.waves` | 65.1 s | 100 s |
| `campaign.headless.lan.orders` | 72.5 s | 110 s |
| `campaign.headless.lan.outcomes` | 50.7 s | 80 s |
| `campaign.headless.lan.exploration` | 92.2 s | 130 s |

The whole group has 60 s for the session, 20 s for each reset and these allowances, so 2,350 s. The LAN group has 120 s for the session, 40 s for each reset and its allowances, so 900 s. The runner allows at most 60 minutes for each group.

### Proofs of the eight prohibitions

The rules that say what must never happen are in `src/godot-game/tests/scenarios/campaign-prohibitions.cjs`. Each one judges live rows, and it has one good and one bad subject in the folder `campaign-prohibitions` beside it. Both come from recorded rows. The bad one is the good one with one change, which its `note` names together with the answer of the rule.

| Rule | Checks | Live rows |
| --- | --- | --- |
| `death-loot` | AC-11, AC-12 | `campaign.headless.belongings` |
| `acid-effect` | AC-16 | `campaign.headless.archetypes` |
| `difficulty` | AC-17, AC-18 | `campaign.headless.nights`. `campaign.headless.lan.start` uses its part for the number of players, because no stage begins there |
| `defender-cue` | AC-23 | `campaign.headless.defenders` |
| `retaliation-notice` | AC-25, AC-26 | `campaign.headless.retaliation`, `campaign.headless.exploration`, `campaign.headless.lan.waves`, `campaign.headless.lan.exploration` |
| `living-count` | AC-28 | `campaign.headless.retaliation` |
| `rally-charge` | AC-38 | `campaign.headless.assault`, `campaign.headless.lan.orders` |
| `hidden-place` | AC-26, AC-51 | `campaign.headless.exploration` and all LAN rows |

A guest gets the list of near things and the world in two messages. In the group run of 8f1644fe the list of one guest was one message ahead twice, and it named a corpse one record before the world had its row. So `hidden-place` excuses a name in a list that is newer than the world, but the first world of that revision must have the row. Its two subjects are older than this rule, so their `revision` is only the number of the record.

`basic.repository` runs the target with all subjects. This command tries one bad subject by hand and must fail with the text of its `note`:

```bash
GSD_PROHIB_SUBJECT=src/godot-game/tests/scenarios/campaign-prohibitions/rally-charge.bad.json node --test src/godot-game/tests/scenarios/campaign-prohibitions.test.cjs
```

### What only a pure test proves

- A real hit that takes no health: `PortalDefenseTests`. The fixture refuses a damage of 0, so the row shows only that a refused hit changes nothing.
- Two destructions in exactly one moment: `RetaliationTests`. Each request of a driver is a moment of its own.
- A Regular wave that still waits at the dawn: `ReleaseQueueTests`. It needs more than 300 s of other work at one portal.
- The exact edges at 2,000 and 30,000 ms: `PortalDefenseTests`.
- The bounds of each draw and the same draw for the same secret (AC-12): `ZombieLoadoutTests`. A mode has one secret, so a row sees one draw of each wave.
- Exhausted reserves, a broken weapon and what happens without room (AC-13): `ZombieAmmunitionTests` and `ZombieLoadoutTests`. An archer dies long before it has shot 24 arrows.
- Which visit of a camp survivor moved which item of the stash: the camp events name no such visit. The row checks where each item was instead.
- An exact tie of two targets of a spit (AC-15): `SpitAndAcidTests`. A driver cannot place two targets at the same distance.
- An arrival or a hit of a retreating zombie exactly at dusk or dawn (AC-33, AC-34): `ZombieRetreatTests`. A driver cannot place either of them exactly on the boundary.
- A survivor who comes to a living portal from its far side (AC-04): `PortalBarrierTests`. The only way there leads through the same portal, its blocker is higher than every jump, a destroyed portal never comes back, recruits appear at the main fire, and no fixture places a survivor. Zombies cross a portal from its far side in every row.
- A kept zombie that carries a weapon: the first zombie of the wave has none, so the shots that would look for another one are never fired here. `shootAt` was tried on its own at 17 to 27 u and hit.
- The fall of a second, inner wall, and a wall that is finished while the warriors still walk (AC-36): `Phase08_E095_WallLostAndRebuilt_MovesThePostAtOnce` in `WarriorAllocationTests`. The second wall needs a clearing 10 u from the stand-ins, so no worker goes there, and a wall needs longer to build than the warriors need for their way.
- The choice of the squad when more than eight are ready (AC-40): `Offer_InjuredOrUnarmed_FillVacanciesOnly` in `RallyOrderTests`.
- A member that is drawn after the death of a player (AC-41): `AssaultReturnTests`. The draw is random, so a row cannot ask for it.
- Both causes of a defeat in one moment, and a defeat before a victory in one moment (AC-08, AC-45): `OutcomePrecedenceTests`. A driver cannot place two hits in one moment.
- The exact edge of the view, 23.999, 24.000 and 24.001 u (AC-26, AC-50): `ExplorationTests`.

## Window group `campaign.solo`

One player in one owned window of 1280 × 720. Every key and every click is a physical one. **These rows have not run in a window yet.** They run for the first time after the review of the phase. Until then their steps were tried in a real game without a window, where nothing is painted and the input is sent to the game itself.

Run the group with `node src/godot-game/tools/game-tests/check.cjs --group campaign.solo`. It starts two processes: the first six rows share one, and `campaign.solo.expanded` has its own run group, because the game reads its texts only once at start. The run opens windows and takes the mouse and the keyboard, so nobody can use the PC meanwhile. The driver is `src/godot-game/tests/scenarios/campaign-solo.cjs`. The control names, the judges and the physical helpers are in `campaign-window.cjs` beside it.

With `KZ_CAMPAIGN_FAST_FRAMES=1` the private copy of the game draws up to 240 pictures per second and does not wait for the screen. Use it only to measure frame times at a high rate.

| ID and order | Mode and clock | Checks | Actions | Expected result |
| --- | --- | --- | --- | --- |
| `campaign.solo.map`, 1 | `camp-siege`, `short`, ends at about 560,000 | AC-50, AC-52, AC-53, AC-56 | Look at the HUD for three seconds. Put food into quick slot 1. Walk to 77 u and press M. With the open map hold D for 500 ms, click beside it, press 1 and E. Press Escape, M and M. Step to 60, 300 and 560 s | The clock text does not change from second to second. The strip and the map show every marker of the record at `640 + 1.9 × u`, and only `right.portal.1` has a name. Wall and tower stand apart. The four inputs change nothing. Escape and M close the map and nothing else. The sun never goes back and stands near the right edge at 560 s |
| `campaign.solo.night`, 2 | `camp-siege`, `short`, ends before 1,690,000 | AC-06, AC-20, AC-52, AC-53, AC-56 | Mute the master sound. Look at the blocked offer of the left rally. Buy 9 archers and 6 workers. Build the right tower, and bring the main building, both walls and that tower to the third tier. Look at the clock at 575 s. Hit the portals (see Times). Stand 3 u in front of the left wall from 1,525 to 1,541 s in real time. Stay on this side for the spitters, then go to the wall of the bloater (see Times) | Three warnings can be read without sound: the clock before the night, the clock in the night, and the reason of a blocked action. The fourth one, the red edge of a hit, is in the defeat row. At least three zombies stand in the night picture and in the fullest ten seconds; in the last dry run there were 14. Spit, splash, burst and stain each show once in the view. Frame times and the pace of the legs are recorded and judged against no limit |
| `campaign.solo.portal`, 3 | `camp`, `short`, ends at about 155,000 | AC-24, AC-26, AC-53, AC-56 | Take bow, arrows and club. Hire Workers and let them build the barracks, because a new camp has six places. Then buy 8 warriors. Look at `right.portal.1` from 4 u and shoot one arrow from 20 u. Go home, take the club into the hand and wait until the defenders are dead. Strike the portal once. Lower its health to 75, 40 and 20 percent and to nothing. Stay for the clip and walk through the gap | The arrow takes 22 and the club 18, and no notice shows. The look fits the health at each step. One picture for each 200 ms of the clip of 7,571 ms. A slow PC makes fewer, but at least 20, and never more than 1,000 ms apart. The fall has one sound and no text. The map shows a ruin. The way is free |
| `campaign.solo.rally`, 4 | `camp-siege`, `short` | AC-37, AC-38, AC-43, AC-52, AC-53, AC-56 | Make seven warriors ready. Drop food at the left rally and start work on the left wall. Read the prompt without a known portal, with seven ready and without money. Then press E in the open inventory, send with E, press E again at once, and recall with E when a member has left the camp. Press E at the main building. At last go to -93 u, hit `left.portal.1` with 1 damage and destroy it, and stay until it is a ruin | Every line says what the record says and fits. The prompt covers neither the food nor the cue of the work. E in the inventory sends no squad, no money and no request. One squad goes for 25 money. The recall takes no key for one second. E opens the camp window only at the main building. A hit makes the rocks of the portal brighter. The beam of the falling portal goes to the right, as at the right portals (U-56), and it is gone at the ruin |
| `campaign.solo.victory`, 5 | `camp-last-portal`, `short` | AC-46, AC-52, AC-53, AC-56 | Hire Workers, let them build the barracks and buy 8 warriors, because a new camp has six places. Destroy the last portal. Walk, jump and shoot beside the card. Hold the pointer beside it and over it. Click on it, press on it and release beside it, and drag the arrows from the hand onto a free place of the storage that it covers. Open a bag window, the camp window, the map and the site panel under it, then the in-run menu with every row of its page Controls, and the question of Main menu. Press Continue, drag the arrows to the same point again, and walk to −318 u and 318 u | The texts of the card fit. The aim cross shows beside the card and not over it. The three mouse checks change nothing. Without the card the same drag moves the arrows, so the place was a right one. The card lies over each panel and leaves tabs and Close free. The in-run menu lies over the card, and Escape goes back to it. Each of the 15 rows of the controls page has its words and its button. Continue changes neither place nor money, and time goes on. The background has no gap at the ends |
| `campaign.solo.defeat`, 6 | `camp-last-portal`, `short` | AC-44, AC-47, AC-53, AC-56 | Go to −24 u, where one arrow of the ranged stand-in hits the player. Win and press Continue. Shoot the main building down with the ranged stand-in, and open the in-run menu while the last arrow flies. Click New run in the first 500 ms. Press E, I, M, Escape and 1 to 4. Click New run | The strip can be read under the red edge of the hit. The defeat closes the in-run menu. The screen names day 1, the main building and the victory on day 1. The early click does nothing. No key opens anything or sends a request. The new run has day 1, the first supplies and people, a whole main building and no known portal. Main menu of this screen is shown by `campaign.solo.expanded` |
| `campaign.solo.expanded`, 7 | `camp-last-portal`, `short`, with the expanded text catalog | AC-53, AC-56 | Look at the HUD. Walk to 77 u, open the map, and page down with a click on its scroll bar. Read the prompt at the right rally. Win, and look at the card alone and over the inventory. Lose the camp and leave with Main menu | Every text is whole, lies inside its panel and crosses no other one. Nothing covers the HUD. Every button can be pressed. In the inventory the clock stands between y 646 and 718. Main menu asks nothing |

### Pictures

A picture is taken only when the older rules of a settled view hold and no campaign surface covers anything (`uncovered`).

| Picture | What must be seen in it |
| --- | --- |
| `campaign-map-rest` | The clock plate with day, phase and stage, the sun, the strip below the action row |
| `campaign-map-strip` | The strip with camp, portal, walls, tower, borders and the token of the player |
| `campaign-map-open` | The large map with its names, legend and note. Wall and tower side by side on both maps |
| `campaign-map-sun-60`, `-300`, `-560` | The sun high at noon with its whole rim. In the morning and in the evening it is low, and trees can hide it at this place |
| `campaign-night-blocked` | The prompt with a blocked Send and its reason in the warning colour |
| `campaign-night-warning` | "Night is close" on the clock plate before it is dark |
| `campaign-night-crowd` | At least three zombies in the dark in front of the wall, readable against the ground. The moon |
| `campaign-night-spit`, `-splash`, `-burst`, `-stain` | The effect of the acid at its place |
| `campaign-portal-intact`, `-damaged`, `-badly`, `-last`, `-ruin` | The look of the portal at its health |
| `campaign-portal-clip` (about 37) | The fall of the portal without a jump between two pictures |
| `campaign-portal-beyond` | The player behind the ruin |
| `campaign-rally-no-target`, `-not-ready`, `-no-money`, `-ready`, `-out`, `-recall`, `-returning` | The prompt at the top of the playfield, from y 140, below the hint. In the first one also the food and the cue of the work on the ground |
| `campaign-rally-camp` | The camp window that E opened at the main building |
| `campaign-rally-portal-intact`, `-flash` | The first left portal before a hit and at most 110 ms after it. The rocks are brighter in the second one |
| `campaign-rally-portal-beam`, `-beam-late`, `-ruin` | The beam to the right of the left portal, 1.3 s and 2.9 s after the destruction, and the ruin without it |
| `campaign-victory-card` | The card over the world with its two buttons |
| `campaign-victory-pointer-beside`, `-over` | The aim cross beside the card, and none over it |
| `campaign-victory-controls-1`, `-2` (more if fewer than eight rows fit) | The rows of the controls page with their buttons, down to "Expand / close map" |
| `campaign-victory-bag`, `-camp`, `-map`, `-site` | The card over the open panel. Nothing of the panel is drawn over it |
| `campaign-victory-menu`, `-leave` | The in-run menu over the card, and its question |
| `campaign-victory-end-left`, `-end-right` | The background at both ends of the map without a gap |
| `campaign-defeat-tint` | The red edge of a hit. The strip can be read under it |
| `campaign-defeat`, `campaign-defeat-new-run` | The defeat screen, and the first view of the new run |
| `campaign-expanded-play`, `-map`, `-map-note`, `-prompt`, `-card`, `-inventory`, `-defeat` | The long texts on each surface |

### Times of the window rows

The limits are 240,000 ms for map, portal, victory, defeat and expanded, and 420,000 ms for night and rally. Each group adds 120,000 ms for the session and 20,000 ms for each reset. The first run in a window gives the real times.

**`campaign.solo.night`.** The zombies of a wave are the same in every run. A hit counts up to 3,500 ms late, and its zombies are ready 2,000 ms after it.

| Hit | Spawns | Arrival at the wall in seconds. For a spitter: 16 u before it |
| --- | --- | --- |
| `left.portal.3` at 1,366,000 | 1,368,500 to 1,378,000 | Runners 1,468 to 1,471, shamblers 1,542 to 1,549, armored 1,567 to 1,574, bloater 1,625, brutes 1,625 to 1,633 |
| `right.portal.3` at 1,366,000 | 1,368,500 to 1,378,000 | Runners 1,466 to 1,472, shamblers 1,541 to 1,547, archers 1,551 to 1,561, armored 1,568, brute 1,633 |
| `left.portal.3` at 1,396,500 | 1,399,000 to 1,408,500 | Runners 1,498 to 1,503, shamblers 1,570 to 1,577, archer 1,588, spitters 1,600 and 1,602, armored 1,604, brute 1,657, bloater 1,659 |
| `right.portal.3` at 1,396,500 | 1,399,000 to 1,408,500 | Runner 1,502, shamblers 1,570 to 1,578, archers 1,584 to 1,586, spitter 1,600, armored 1,606, brutes 1,658 to 1,662 |
| `left.portal.2` at 1,426,000 | 1,428,500 to 1,437,500 | Shamblers 1,539 to 1,548, spitter 1,555 |
| `left.portal.1` at 1,486,000 | 1,488,500 to 1,497,000 | Shamblers 1,539 to 1,548 |

The times come from the waves of the core and the speeds of the table. The first dry runs had other zombies, because each zombie got a new start value later in this phase (U-96). Four dry runs of the last form passed with the zombies of this table: the spawns and arrivals agree within a second.

- **Crowd.** The shamblers of the three left portals come to the wall together. The first hits of an earlier form brought them one after the other, and warriors on their way back from the loot had killed many of them, so the view held 3 to 12 zombies. Before nightfall the first zombie is now still 80 u away.
- **View.** The archers of the left tower hit a zombie from 34 to 37 u on. So the player stands 3 u in front of the wall, and his view reaches 44 u. The row looks at the crowd from 1,525 to 1,541 s and takes the fullest 10 s of it.
- **Figures.** The draw record names the figure of each zombie near the camera, living or dead. The picture of the crowd needs a figure for every zombie that the state has in the view, and at least three of them on the screen. The time with a crowd counts only when at least three quarters of its pictures show three zombies or more. In the last run without a window all 573 pictures did.
- **Warriors.** The row buys nine archers and no more warriors with clubs. With nine clubs on the left side some of them often lived through the crowd, walked up to 75 u out and killed the spitters there, so in about half of the runs no spit came into the view. Now the spitter of `left.portal.2` stops at the left wall at about 1,555 s and spits over it. Two more come at about 1,600 s. The player stands 4 u behind the wall, and the row leaves this side at 1,585 s at the latest.
- **Missing kinds.** While a spitter or a bloater that arrives in the night is missing, the row hits `left.portal.3` and `right.portal.3` again at 1,396,500 and 1,427,000. When none comes it stops with `CAMPAIGN_NIGHT_KIND_MISSING`. The first waves of both far portals have no spitter, so the hits at 1,396,500 come in every run.
- **Bloater.** Both bloaters come to the left wall. The archers of a tower kill a bloater about 19 u before the wall. So the player goes 5 u in front of the wall for that picture. The spitters stand 16 u away and hit him there, twelve health each time. So he goes out only when the bloater is about 24 s from the wall, and back behind the wall when he has less than 50 health. From there he still sees 11 u of the last way. In the last dry run the bloater burst at 1,617 s in that part.

### Rules for a picture

- **Markers.** They are drawn and are no controls. `markersOf` looks for each one in the picture of the same draw, one pixel to the left or right is allowed. Where two of them overlap only the upper one counts.
- **Flash and beam.** The flash of a hit lasts 150 ms. The row asks for the picture when a draw shows the lost health, and with a picture later than 110 ms it hits once more, at most three times. `flashSeen` compares the rocks with the picture before the hit. The view is full of the beam from 1,286 to 3,143 ms, so its two pictures are taken at the first and near the last of these times. At 1.0 s there is only a small cloud.
- **Order.** Each control in a draw record has `z` and `layer`: what lies above what.
- **Names on the map.** Only a player name may end in an ellipsis, and only at 240 px.
- **Samples.** The self-tests use draws and rows that the real game recorded without a window (`campaign-window/draws.json` and `rows.json`). The pictures in them are painted by the test, because a game without a window has none.

## Window group `campaign.lan`

A host and one guest, each in an owned window of 1280 × 720, side by side on one desktop. The guest joins by address. **These rows have not run in a window yet**, like those for one player. Run the group with `node src/godot-game/tools/game-tests/check.cjs --group campaign.lan`. The driver is `src/godot-game/tests/scenarios/campaign-lan.cjs`.

**One keyboard and one mouse for two windows.** A player gets the focus right before each of his own actions, and the driver waits until his draw says so. No step needs the focus in both windows. Steps of the clock, hits of a fixture and pictures need no focus. Where the order of two players matters, the second one presses only after a draw of the first one shows the result.

| ID and order | Mode and clock | Checks | Actions | Expected result |
| --- | --- | --- | --- | --- |
| `campaign.lan.night`, 1 | `camp-siege`, `short`, ends at about 1,541,000 | AC-20, AC-50, AC-52, AC-53, AC-56 | Both stand at −2 u, then go to the two walls. The host opens the map with M. The guest gets the focus and walks to 77 u. The host gets the focus back and closes the map with M. The host buys recruits until the camp has 24 warriors, nine of them archers. Both look at the clock at 575 s and stay five seconds at the left wall. The host hits the left portals as in the night for one player. Both stand 3 u in front of the left wall from 1,525 to 1,541 s in real time | Tokens at one place stand 24 px apart, each with a tick at its true place. The roster names both players and leaves the notice slot and the prompt free. The map of the host stays open without the focus and shows the portal that the guest finds. Both screens show the same zombies at one host time, at least three, and the moon at one place. The frame times of both windows are recorded and judged against no limit |
| `campaign.lan.rally`, 2 | `camp-siege`, `short` | AC-38, AC-43, AC-53, AC-56 | The guest takes money, finds the first left portal and comes to the left rally. The host makes eight warriors ready and comes too. The guest sends. When a member is outside the border the host recalls. When the squad is home, the relay holds what the host sends: the host presses E, and when his own draw shows the squad, the guest presses E at his old offer. The guest walks away and comes back. At last the relay holds the host again: the guest walks out of the reach of the rally and presses E while his window still offers the recall | Only the player who sends pays 25, and a recall is free. Both prompts show the same squad and the same number on the way home. The late guest reads in his prompt why no squad goes, in at most two lines, and pays nothing. After he comes back the old words are gone, less than 6 s after they came, because then they would go anyway. The last recall is refused after he has left. The prompt is gone and the notice slot says why. The squad stays out and nobody pays |
| `campaign.lan.outcomes`, 3 | `camp-last-portal`, `short` | AC-46, AC-48, AC-49, AC-53, AC-56 | The host destroys the last portal while both stand at one place. The guest opens and closes the camp window under his card, dies by the club of the stand-in and clicks Respawn. The host dies the same way, opens and closes the map and clicks Continue while he watches, then respawns. The stand-in shoots the main building down. The guest clicks Main menu | The card shows on both screens for one host time and with one day. The guest has a note and no Continue. The card stands beside the card of a player who watches, and 8 px below the transfer notice. After the map the button of the spectator has the focus again. Continue closes both cards. Both screens show one defeat with the earlier victory. Only the host has New run. Main menu takes only the guest away and asks nothing |

### Pictures of two players

| Picture | What must be seen in it |
| --- | --- |
| `campaign-lan-together`, `-apart` (both players) | Two tokens side by side with their ticks, then each at its place. The roster at the upper right |
| `campaign-lan-map` (both) | The open map of the host with the token of the guest at his portal |
| `campaign-lan-night-crowd` (both) | At least three zombies in the dark and the moon, at the same places on both screens |
| `campaign-lan-rally-ready`, `-out`, `-returning` (both) | The same offer, squad and number on both screens |
| `campaign-lan-rally-refused`, `-back` (guest) | The refusal inside the prompt, and the prompt without it |
| `campaign-lan-rally-notice` (guest) | No prompt, and "Squad not recalled: You are out of reach." in the notice slot |
| `campaign-lan-victory` (both) | The card with the name labels behind it. The guest has only Main menu and a note |
| `campaign-lan-camp` (guest) | The camp window under the card, tabs and Close free |
| `campaign-lan-watching` (guest, then host), `-watching-map` (host) | The card beside the card of the spectator, and the map over the world |
| `campaign-lan-transfer` (guest) | The transfer notice above the card |
| `campaign-lan-defeat` (both) | The same defeat; New run only on the host |

### Rules for two players

- **Nine archers.** An archer fetches arrows until he has 60, and the stash of `camp-siege` has 540. A tenth archer could wait for his arrows for ever, so the others get clubs.
- **The figures of a guest are late.** A guest plays the figures back on his own clock. When the clock of the host jumps by a fixture step, the old delay stays for about 17 s. In a real game the clock never jumps, so no player sees this. Each draw record has the host time of its figures (`campaign.Crowd.Elapsed`), and the row waits until it is at most 300 ms behind the newest state. A picture then allows 600 ms. The three pictures after a held relay show only the prompt or the notice, so they allow any delay. Moments that need both players begin 20 s of real time earlier.
- **A squad at an old offer.** Whether a guest presses at an old offer would depend on the speed of the network. So the guest joins over a relay on this PC (`openRoad`). It can hold what the host sends for at most 6 s, and what the guest sends always arrives. The host owns the state, so his offer is never old. For this reason the host wins the race and the guest loses it.
- **A refusal after the way.** The prompt of a guest follows what the host tells him. While the relay holds this, he walks until the state of the host has him 3.5 u from the rally, and the reach is 3 u. Then he presses E at his old offer. The answer of the host comes after the states that show him away, so it always finds the prompt gone.
- **Notice slot.** The notice lies over the lines of stamina, load and speed in the HUD for its two seconds, as every notice in this slot does. `uncovered` allows this for these lines only.
- **Refused input.** A key goes only to an offer that the draw of this player shows as usable. When it is another one the row stops with `CAMPAIGN_CONTEST`, and no key is sent.
- **Map and roster.** With four players the fourth name reaches y 124, and the open map begins at y 112. The interface contract allows this, so `uncovered` does too, but only for the rows below y 112.
- **Hidden facts.** Each draw of the guest goes through the same check as in the older LAN rows: it holds no fact that only the host may know.

### Rows for four players

`campaign.lan.night.four-player`, `campaign.lan.rally.four-player` and `campaign.lan.outcomes.four-player` are planned for owner 11 (U-11, U-22). They use the same bodies with three guests. Nobody runs them in this phase. A row without `.four-player` never opens more than two windows; a test of the catalog checks this.

## Budgets

The limit of a row counts from its start. A window row that needs longer fails by itself with `CAMPAIGN_ROW_LIMIT`, which names what it waited for. Then it is reset and the next row starts. A step of host time that a row repeats until something happens has its own limit in host time (`CAMPAIGN_TIME`), and it stops at once when no time can bring it about (`CAMPAIGN_HOPELESS`). Each finished row keeps its result when the group is stopped later. A group adds its session and one reset for each row, and the runner adds 5 minutes for the whole process. No group may need more than 60 minutes.

| Group | Limit of a row | Session, reset | Limit of the group | Expected |
| --- | --- | --- | --- | --- |
| `campaign.headless` (13 rows) and `campaign.headless.lan` (5) | see [Measured seconds](#measured-seconds) | see there | 39 and 14 minutes | 24 minutes with the build |
| `campaign.solo` (6) | 240 s; night and rally 420 s | 120 s, 20 s | 34 minutes | 5 to 6 minutes |
| `campaign.solo.expanded` (1) | 240 s | 120 s, 20 s | 6.3 minutes | 1 to 2 minutes |
| `campaign.lan` (3) | 360 s | 180 s, 30 s | 22.5 minutes | 6 to 8 minutes |
| `campaign.lan.four-player` (3, owner 11) | 480 s | 180 s, 30 s | 28.5 minutes | not measured |

Dry runs without a window needed 166 to 181 s for `campaign.lan.night`, 32 to 54 s for `campaign.lan.rally` and 81 to 95 s for `campaign.lan.outcomes`. They wrote 2.2, 0.7 and 0.8 GB of records, and 3.5 GB as one group. In a window each click and each picture costs more. After the first pass in a window each limit becomes at least 1.4 times the slowest pass.

First pass in a window, on 2026-12-26: map 13 s, night 137 s, portal 36 s, rally 25 s, victory 27 s, defeat 54 s and expanded 58 s for one player; night 167 s, rally 32 s and outcomes 82 s on the LAN. All limits of the table fit and stay. A row of `campaign.inspection` took 45 to 92 s. Its short rows had 85 s; they now have 90 s for the item preview and 110 s for the map.

## Selection

- **A change in `campaign-lan.cjs`** selects the three LAN window rows. A change in `campaign-solo.cjs` or `campaign-window.cjs` selects all window rows of the campaign, because the LAN driver uses both files.
- **A change of the game** (camp, foundation, copy, configuration) selects by the tags in `impact` of the catalog. Then the older camp, survivors, LAN and gameplay rows come too.
- **At the end of this phase** all 39 active rows of owner 8 are `due in this phase`: 18 headless, 7 for one player, 3 LAN and 11 inspection rows.

The selection against `origin/dev` was printed on 2026-12-24 without running it: `select` with `phase-end`, phase 8 and the files from `changedPaths`. It has 177 rows, 85 of them with a window. No row of owner 8 is missing, and none came unexpected.

### Window rows for the first run

All 85 rows. The minutes of older groups are measured passes of Phase 7. The space is what one run writes; the review keeps the runs, so the space of all lines adds up. Keep 20 GB free on D: beyond that.

| Order | Rows | Why | Minutes | Space |
| --- | --- | --- | --- | --- |
| Run 1 | `campaign.solo.map` | new; shows that input, focus and pictures work | 2 | 0.2 GB |
| Run 2 | `campaign.inspection`, 11 rows | new | 12 | 1 GB |
| Run 3 | `campaign.solo` without the map, and `campaign.solo.expanded`, 6 rows | new | 7 | 2 GB |
| Run 4 | `campaign.lan`, 3 rows | new | 8 | 4 GB |
| Run 5 | `camp.solo`, 8 rows; `camp.solo.night` was changed in this phase | changed screens, and `survivors-rendered.cjs` changed | 4 | 1 GB |
| Run 6 | `camp.lan` (3), `survivors.solo` (6), `survivors.lan` (3) | the same | 3 | 1 GB |
| Run 7 | `camp.inspection`, 6 rows | changed screens | 7 | 1 GB |
| Run 8 | `gameplay-checks.rendered` (9), `lan-checks.rendered` (10), `hub-navigation` (1) | changed foundation | 10 | 1 GB |
| Run 9 | `survivors.inspection`, 18 rows | baseline of each phase | 30 | 1 GB |

That is about 85 minutes without repairs. The space of the older groups is an estimate; only the campaign rows were measured, in dry runs.

Set `KZ_GODOT` first, and write the review file `.local/temp/campaign-review.json` for the tested commit. No command needs more than 60 minutes:

```bash
C="node src/godot-game/tools/game-tests/check.cjs"
R="--review .local/temp/campaign-review.json"
W=asset-pipeline.UIH.WORLD-ITEM-PREVIEW U=asset-pipeline.UIH.UI-FIXTURE-PREVIEW
S=campaign.solo L=lan-checks.rendered G=gameplay-checks.rendered F=asset-pipeline.UIH.UI-FORMS-CONTROLS
P=asset-pipeline.UIH.CHARACTER-PREVIEW K=asset-pipeline.UIH.UI-COLLECTIONS H=asset-pipeline.heldout

$C --case $S.map $R                                                                                    # Run 1
$C --case $W.empty,$W.loading,$W.error,$W.overflow,$W.long-text,$U.empty,$U.loading,$U.error,$U.partial,$U.overflow,$U.long-text $R   # Run 2
$C --case $S.night,$S.portal,$S.rally,$S.victory,$S.defeat,$S.expanded $R                              # Run 3
$C --group campaign.lan $R                                                                             # Run 4
$C --group camp.solo $R                                                                                # Run 5
$C --case camp.lan.purchase,camp.lan.sales,camp.lan.sites,survivors.solo.world,survivors.solo.movement,survivors.solo.inventory,survivors.solo.stash,survivors.solo.combat,survivors.solo.life,survivors.lan.population,survivors.lan.conflicts,survivors.lan.succession $R   # Run 6
$C --case $F.empty,$F.loading,$F.error,$F.partial,$F.overflow,$F.long-text $R                          # Run 7
$C --case $G.tracer,$G.menu,$G.directions,$G.distance,$G.world,$G.lifecycle,$G.focus,$G.quit,$G.resources,$L.entry,$L.browser,$L.join-errors,$L.profiles,$L.moving-join,$L.walkers,$L.focus,$L.guest-lifecycle,$L.host-end,$L.host-loss,asset-pipeline.rendered.hub-navigation $R   # Run 8
$C --case $H.H14,$H.H16,$H.H17,$H.H18,$P.empty,$P.loading,$P.error,$P.partial,$P.overflow,$P.long-text,$K.empty,$K.loading,$K.error,$K.populated,$K.partial,$K.overflow,$K.zero-one-many,$K.long-text $R   # Run 9
```

Run `campaign.lan.night` while nothing else loads the PC. Two games share one processor there, and the row needs enough pictures of the crowd in both of them. For the measurement at a high rate run `campaign.solo.night` once more with `KZ_CAMPAIGN_FAST_FRAMES=1`; this writes up to 4 GB.

## Ownership

| Rows | Owner | State |
| --- | --- | --- |
| 18 headless, 7 solo, 3 LAN and 11 inspection rows of the campaign | 8 | active |
| The three `.four-player` rows: four windows, and players on Windows and Linux together | 11 | planned |
| A run that was saved and loaded in each of these states | 9 | no row yet |
| `A-01`, `A-02`, `A-07`, `A-08`, `A-09`, `A-14`, `A-16`, `A-17`, `A-26`, `A-31`, `A-32`, `A-33`, `A-36` and `A-37`: the acceptance scenarios of the specification for the release | 8 | stay planned; the campaign rows name them as their source |

## Checks of the interface

### From rendered check to row

Each of the 13 rendered checks and 3 backstops of [08-UI-SPEC.md](08-UI-SPEC.md) belongs to a window row or to a test class. No entry is open.

| Check of 08-UI-SPEC | Window row | How it is judged |
| --- | --- | --- |
| 1 strip readable, also under the damage tint | `campaign.solo.map`; tint in `campaign.solo.defeat` | geometry by judge, picture looked at |
| 2 height of the roster with its 24 px font | `campaign.lan.night` | judges `rosterFits` and `rosterBottom`; the measured lower edge is in the evidence as `roster` |
| 3 prompt on the ground, with loot and work cues, 120 px form | `campaign.solo.rally` | judge `uncovered`, picture |
| 4 night readable | `campaign.solo.night`; a badly damaged portal at night in `camp.solo.night` (`night-portal-damaged`) | picture, judges `stageLook` and `flashOver` for the portal |
| 5 sun and moon near the edges, sun rim | `campaign.solo.map` (sun), `campaign.solo.night` (moon) | position from `Sky`, picture |
| 6 parallax without a gap at both map ends | `campaign.solo.victory`, after Continue | picture at both ends |
| 7 real widths of bold and Display text | `campaign.solo.map`, `campaign.solo.victory`, `campaign.solo.defeat` | judge `textFits` |
| 8 card above inventory, camp window, site panel and map, with a bag window under it; name labels; spectator card; transfer notice | `campaign.solo.victory`; labels, spectator card and transfer notice in `campaign.lan.outcomes` | judges `cardAbove`, `cardBesideSpectator`, `cardBelowNotice`, pictures |
| 9 aim cross and pointer, no attack from a click, no move from a drag | `campaign.solo.victory` | item and stamina values; judge `crossBesideCard` on the two pictures of the pointer |
| 10 damage looks and the full destruction clip | `campaign.solo.portal`; flash of a hit and a left portal in `campaign.solo.rally` | stage values, one picture per stage; judges `flashSeen` and `beamRight` |
| 11 longest normal texts: blocked Send with each reason, rejection, last 30 s of daylight | `campaign.solo.rally` (reasons), `campaign.lan.rally` (rejection in the prompt and in the notice slot), `campaign.solo.night` (clock) | judges `textFits`, `refusedInPrompt`, `refusedInSlot` |
| 12 wall and tower side by side on both maps | `campaign.solo.map` | marker distance, picture |
| 13 expanded catalog on every new surface | `campaign.solo.expanded` | judges `textFits`, `uncovered`, `reachable` |
| Backstop: HUD, strip, prompt and card cover nothing | every campaign window row | judge `uncovered` on every picture |
| Backstop: four tokens in 24 px steps | two tokens in `campaign.lan.night`; four by `MapViewTests`; four windows are planned for owner 11 (U-22) | tick and step values, picture |
| Backstop: complete expanded catalog | `campaign.solo.expanded` | as check 13 |

A rejection that arrives after the player walked away shows in the notice slot. `RallyPromptTests` proves the rule, and `campaign.lan.rally` shows it. `campaign.solo.expanded` works out the most room that the longest of these texts can need at the slot width of 580 px: at most 8 lines, which end at y 280.
